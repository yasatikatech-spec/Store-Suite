using Microsoft.Extensions.Caching.Memory;
using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class ProductItemService : IProductItemService
{
    private const string StorefrontCacheKey = "ProductItemService.PublishedForStorefront";

    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemoryCache _cache;
    private readonly ITenantContext? _tenantContext;

    public ProductItemService(IUnitOfWork unitOfWork, IMemoryCache cache, ITenantContext? tenantContext = null)
    {
        _unitOfWork = unitOfWork;
        _cache = cache;
        _tenantContext = tenantContext;
    }

    private string GetStorefrontCacheKey() =>
        $"{StorefrontCacheKey}:{_tenantContext?.CurrentTenant?.Slug ?? "default"}";

    public async Task<IReadOnlyList<ProductItemDto>> GetAllAsync()
    {
        var items = await _unitOfWork.ProductItems.GetAllWithCategoryAsync();
        return items.Select(i => i.ToDto()).ToList();
    }

    public async Task<PagedResult<ProductItemDto>> GetPagedAsync(string? search, int? categoryId, bool? isPublishedOnline, string? stockFilter, string? sortBy, string? sortDir, int page, int pageSize)
    {
        var (items, totalCount) = await _unitOfWork.ProductItems.GetPagedWithCategoryAsync(search, categoryId, isPublishedOnline, stockFilter, sortBy, sortDir, page, pageSize);
        return new PagedResult<ProductItemDto>
        {
            Items = items.Select(i => i.ToDto()).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ProductItemDto?> GetByIdAsync(int id)
    {
        var item = await _unitOfWork.ProductItems.GetByIdWithCategoryAsync(id);
        return item?.ToDto();
    }

    public async Task<IReadOnlyList<ProductItemDto>> GetLowStockAsync()
    {
        var items = await _unitOfWork.ProductItems.GetLowStockAsync();
        return items.Select(i => i.ToDto()).ToList();
    }

    // The heaviest query in the app (every product, batch, image, and attribute value, joined) -
    // and nearly every Storefront action calls it at least once (Home, Catalog, Product, Cart,
    // Checkout x3, Wishlist, Special Offers), so this full-catalog join was re-running on almost
    // every page view. A short cache collapses that burst into one DB round trip per window across
    // every concurrent visitor. 30s keeps stock/price edits visible almost immediately without
    // needing invalidation wired into every mutation path that touches what this reads
    // (ProductItemService, ProductBatchService, SaleService, PurchaseOrderService,
    // StockCorrectionService).
    public async Task<IReadOnlyList<ProductItemDto>> GetPublishedForStorefrontAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var cacheKey = GetStorefrontCacheKey();
        if (_cache.TryGetValue(cacheKey, out IReadOnlyList<ProductItemDto>? cached) && cached is not null)
        {
            return cached;
        }

        var items = await _unitOfWork.ProductItems.GetAllWithCategoryAsync(cancellationToken);
        var result = items
            .Where(i => i.IsPublishedOnline && i.IsActive && i.StorefrontPrice.HasValue)
            .Select(i => i.ToDto())
            .ToList();

        _cache.Set(cacheKey, (IReadOnlyList<ProductItemDto>)result, TimeSpan.FromSeconds(30));
        return result;
    }

    public async Task<ServiceResult<ProductItemDto>> CreateAsync(ProductItemDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Sku))
        {
            dto.Sku = await GenerateUniqueSkuAsync(dto.Name);
        }
        else
        {
            dto.Sku = dto.Sku.Trim();
        }

        if (string.IsNullOrWhiteSpace(dto.Barcode))
        {
            dto.Barcode = dto.Sku;
        }
        else
        {
            dto.Barcode = dto.Barcode.Trim();
        }

        if ((await _unitOfWork.ProductItems.FindAsync(p => p.Sku == dto.Sku)).Count > 0)
        {
            return ServiceResult<ProductItemDto>.Failure($"SKU '{dto.Sku}' is already in use.");
        }

        var category = await _unitOfWork.Categories.GetByIdAsync(dto.CategoryId);
        if (category is null)
        {
            return ServiceResult<ProductItemDto>.Failure("Selected category does not exist.");
        }

        if (category.ProductTypeId != dto.ProductTypeId)
        {
            return ServiceResult<ProductItemDto>.Failure("Selected category does not belong to the chosen product type.");
        }

        var productType = await _unitOfWork.ProductTypes.GetByIdWithAttributesAsync(dto.ProductTypeId);
        if (productType is null)
        {
            return ServiceResult<ProductItemDto>.Failure("Selected product type does not exist.");
        }

        var attributeError = ValidateAttributeValues(productType, dto.AttributeValues);
        if (attributeError is not null)
        {
            return ServiceResult<ProductItemDto>.Failure(attributeError);
        }

        var item = new ProductItem
        {
            Sku = dto.Sku,
            Barcode = string.IsNullOrWhiteSpace(dto.Barcode) ? null : dto.Barcode.Trim(),
            Name = dto.Name,
            Description = dto.Description,
            CategoryId = dto.CategoryId,
            ProductTypeId = dto.ProductTypeId,
            ReorderLevel = dto.ReorderLevel,
            GstRate = Math.Clamp(dto.GstRate, 0m, 100m),
            HsnCode = string.IsNullOrWhiteSpace(dto.HsnCode) ? null : dto.HsnCode.Trim(),
            IsActive = dto.IsActive,
            StorefrontPrice = dto.StorefrontPrice,
            CompareAtPrice = dto.CompareAtPrice,
            IsPublishedOnline = dto.IsPublishedOnline,
            IsFeatured = dto.IsFeatured,
            IsMarkedOutOfStock = dto.IsMarkedOutOfStock
        };
        ApplyAttributeValues(item, productType, dto.AttributeValues);
        ApplyImages(item, dto.Images);

        await _unitOfWork.ProductItems.AddAsync(item);
        await _unitOfWork.SaveChangesAsync();

        item.Category = category;
        item.ProductType = productType;
        return ServiceResult<ProductItemDto>.Success(item.ToDto());
    }

    private async Task<string> GenerateUniqueSkuAsync(string productName)
    {
        var words = new string((productName ?? string.Empty)
            .Select(c => char.IsLetterOrDigit(c) || char.IsWhiteSpace(c) ? char.ToUpperInvariant(c) : ' ')
            .ToArray())
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(w => w.Length > 3 ? w[..3] : w)
            .ToList();

        var prefix = words.Count > 0 ? string.Join('-', words) : "PRD";
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var suffix = Random.Shared.Next(1000, 10000);
            var candidate = $"{prefix}-{suffix}";
            if ((await _unitOfWork.ProductItems.FindAsync(p => p.Sku == candidate)).Count == 0)
            {
                return candidate;
            }
        }

        return $"{prefix}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
    }

    public async Task<ServiceResult<ProductItemDto>> UpdateAsync(ProductItemDto dto)
    {
        var item = await _unitOfWork.ProductItems.GetByIdWithCategoryAsync(dto.Id);
        if (item is null)
        {
            return ServiceResult<ProductItemDto>.Failure("Product not found.");
        }

        if (item.ProductTypeId != dto.ProductTypeId)
        {
            return ServiceResult<ProductItemDto>.Failure("Product type cannot be changed after creation.");
        }

        if (!string.Equals(dto.Sku, item.Sku, StringComparison.Ordinal))
        {
            return ServiceResult<ProductItemDto>.Failure("SKU is generated automatically and cannot be changed.");
        }

        var category = await _unitOfWork.Categories.GetByIdAsync(dto.CategoryId);
        if (category is null)
        {
            return ServiceResult<ProductItemDto>.Failure("Selected category does not exist.");
        }

        if (category.ProductTypeId != dto.ProductTypeId)
        {
            return ServiceResult<ProductItemDto>.Failure("Selected category does not belong to the chosen product type.");
        }

        var productType = await _unitOfWork.ProductTypes.GetByIdWithAttributesAsync(dto.ProductTypeId);
        if (productType is null)
        {
            return ServiceResult<ProductItemDto>.Failure("Selected product type does not exist.");
        }

        var attributeError = ValidateAttributeValues(productType, dto.AttributeValues);
        if (attributeError is not null)
        {
            return ServiceResult<ProductItemDto>.Failure(attributeError);
        }

        item.Name = dto.Name;
        item.Barcode = string.IsNullOrWhiteSpace(dto.Barcode) ? null : dto.Barcode.Trim();
        item.Description = dto.Description;
        item.CategoryId = dto.CategoryId;
        item.ReorderLevel = dto.ReorderLevel;
        item.GstRate = Math.Clamp(dto.GstRate, 0m, 100m);
        item.HsnCode = string.IsNullOrWhiteSpace(dto.HsnCode) ? null : dto.HsnCode.Trim();
        item.IsActive = dto.IsActive;
        item.StorefrontPrice = dto.StorefrontPrice;
        item.CompareAtPrice = dto.CompareAtPrice;
        item.IsPublishedOnline = dto.IsPublishedOnline;
        item.IsFeatured = dto.IsFeatured;
        item.IsMarkedOutOfStock = dto.IsMarkedOutOfStock;
        item.UpdatedAt = DateTime.UtcNow;
        ApplyAttributeValues(item, productType, dto.AttributeValues);
        ApplyImages(item, dto.Images);

        _unitOfWork.ProductItems.Update(item);
        await _unitOfWork.SaveChangesAsync();

        item.Category = category;
        item.ProductType = productType;
        return ServiceResult<ProductItemDto>.Success(item.ToDto());
    }

    private static string? ValidateAttributeValues(ProductType productType, List<ProductAttributeValueDto> submitted)
    {
        foreach (var attribute in productType.Attributes)
        {
            var value = submitted.FirstOrDefault(v => v.ProductTypeAttributeId == attribute.Id)?.Value;

            if (attribute.IsRequired && string.IsNullOrWhiteSpace(value))
            {
                return $"'{attribute.Name}' is required.";
            }

            if (attribute.DataType == ProductAttributeDataType.Number && !string.IsNullOrWhiteSpace(value)
                && !decimal.TryParse(value, out _))
            {
                return $"'{attribute.Name}' must be a number.";
            }
        }

        return null;
    }

    private static void ApplyImages(ProductItem item, List<ProductImageDto> images)
    {
        item.Images.Clear();
        for (var i = 0; i < images.Count; i++)
        {
            item.Images.Add(new ProductImage { ImageUrl = images[i].Url, Description = images[i].Description, DisplayOrder = i });
        }
    }

    private static void ApplyAttributeValues(ProductItem item, ProductType productType, List<ProductAttributeValueDto> submitted)
    {
        foreach (var existing in item.AttributeValues.ToList())
        {
            if (productType.Attributes.All(a => a.Id != existing.ProductTypeAttributeId))
            {
                item.AttributeValues.Remove(existing);
            }
        }

        foreach (var attribute in productType.Attributes)
        {
            var submittedEntry = submitted.FirstOrDefault(v => v.ProductTypeAttributeId == attribute.Id);
            // No entry at all (as opposed to one submitted with a blank value) means this
            // attribute was never presented to the caller — e.g. Excel import and the
            // Purchase Order "quick add product" flow don't collect attribute values at all.
            // Fall back to the product type's configured default rather than leaving it null.
            var value = submittedEntry is not null ? submittedEntry.Value : attribute.DefaultValue;
            var existing = item.AttributeValues.FirstOrDefault(v => v.ProductTypeAttributeId == attribute.Id);

            if (existing is not null)
            {
                existing.Value = value;
            }
            else
            {
                item.AttributeValues.Add(new ProductItemAttributeValue
                {
                    ProductTypeAttributeId = attribute.Id,
                    ProductTypeAttribute = attribute,
                    Value = value
                });
            }
        }
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var item = await _unitOfWork.ProductItems.GetByIdAsync(id);
        if (item is null)
        {
            return ServiceResult.Failure("Product not found.");
        }

        _unitOfWork.ProductItems.Remove(item);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }
}
