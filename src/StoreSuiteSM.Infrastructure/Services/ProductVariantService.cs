using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Services;

public interface IProductVariantService
{
    Task<IReadOnlyList<ProductGroupDto>> GetAllGroupsAsync(CancellationToken cancellationToken = default);
    Task<ProductGroupDto?> GetGroupByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ProductGroupDto?> GetGroupByVariantIdAsync(int variantId, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductGroupDto>> SaveGroupAsync(UpsertProductGroupRequest request, CancellationToken cancellationToken = default);
}

public sealed partial class ProductVariantService(ApplicationDbContext dbContext) : IProductVariantService
{
    [GeneratedRegex("[^A-Z0-9]")]
    private static partial Regex NonAlphaNumRegex();

    public async Task<IReadOnlyList<ProductGroupDto>> GetAllGroupsAsync(CancellationToken cancellationToken = default)
    {
        var products = await dbContext.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.ProductType)
            .Include(p => p.Variants)
                .ThenInclude(v => v.AttributeValues)
                    .ThenInclude(av => av.Attribute)
            .OrderByDescending(p => p.Id)
            .ToListAsync(cancellationToken);

        var stockByVariantId = await dbContext.ProductBatches
            .AsNoTracking()
            .GroupBy(b => b.ProductItemId)
            .Select(g => new { VariantId = g.Key, Qty = g.Sum(b => b.QuantityRemaining) })
            .ToDictionaryAsync(x => x.VariantId, x => x.Qty, cancellationToken);

        return products.Select(p => MapToDto(p, stockByVariantId)).ToList();
    }

    public async Task<ProductGroupDto?> GetGroupByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await dbContext.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.ProductType)
            .Include(p => p.Variants)
                .ThenInclude(v => v.AttributeValues)
                    .ThenInclude(av => av.Attribute)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null) return null;

        var variantIds = product.Variants.Select(v => v.Id).ToList();
        var stockByVariantId = await dbContext.ProductBatches
            .AsNoTracking()
            .Where(b => variantIds.Contains(b.ProductItemId))
            .GroupBy(b => b.ProductItemId)
            .Select(g => new { VariantId = g.Key, Qty = g.Sum(b => b.QuantityRemaining) })
            .ToDictionaryAsync(x => x.VariantId, x => x.Qty, cancellationToken);

        return MapToDto(product, stockByVariantId);
    }

    public async Task<ProductGroupDto?> GetGroupByVariantIdAsync(int variantId, CancellationToken cancellationToken = default)
    {
        var variant = await dbContext.ProductVariants
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == variantId, cancellationToken);
        return variant is null ? null : await GetGroupByIdAsync(variant.ProductId, cancellationToken);
    }

    public async Task<ServiceResult<ProductGroupDto>> SaveGroupAsync(
        UpsertProductGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return ServiceResult<ProductGroupDto>.Failure("Product name is required.");
        }

        var category = await dbContext.Categories.FirstOrDefaultAsync(c => c.Id == request.CategoryId, cancellationToken);
        if (category is null)
        {
            return ServiceResult<ProductGroupDto>.Failure("Selected category does not exist.");
        }

        if (category.ProductTypeId != request.ProductTypeId)
        {
            return ServiceResult<ProductGroupDto>.Failure("Selected category does not belong to the chosen product type.");
        }

        var companyId = dbContext.CurrentCompanyId;
        var isNpgsql = dbContext.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;

        Product product;
        if (request.Id > 0)
        {
            product = await dbContext.Products
                .Include(p => p.Variants)
                    .ThenInclude(v => v.AttributeValues)
                .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken)
                ?? throw new InvalidOperationException("Product not found.");

            product.Name = request.Name.Trim();
            product.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
            product.CategoryId = request.CategoryId;
            product.ProductTypeId = request.ProductTypeId;
            product.GstRate = request.GstRate;
            product.HsnCode = string.IsNullOrWhiteSpace(request.HsnCode) ? null : request.HsnCode.Trim();
            product.IsActive = request.IsActive;
            product.IsPublishedOnline = request.IsPublishedOnline;
            product.IsFeatured = request.IsFeatured;
            product.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            product = new Product
            {
                CompanyId = companyId,
                Name = request.Name.Trim(),
                Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
                CategoryId = request.CategoryId,
                ProductTypeId = request.ProductTypeId,
                GstRate = request.GstRate,
                HsnCode = string.IsNullOrWhiteSpace(request.HsnCode) ? null : request.HsnCode.Trim(),
                IsActive = request.IsActive,
                IsPublishedOnline = request.IsPublishedOnline,
                IsFeatured = request.IsFeatured
            };
            dbContext.Products.Add(product);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var incomingVariants = request.Variants.Count > 0
            ? request.Variants
            : new List<UpsertProductVariantRequest>
            {
                new()
                {
                    VariantName = "Default",
                    IsDefault = true,
                    IsActive = request.IsActive,
                    ReorderLevel = 5
                }
            };

        var existingSkus = (await dbContext.ProductVariants
            .Where(v => v.CompanyId == companyId && v.ProductId != product.Id)
            .Select(v => v.Sku)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var existingBarcodes = (await dbContext.ProductVariants
            .Where(v => v.CompanyId == companyId && v.ProductId != product.Id && v.Barcode != null)
            .Select(v => v.Barcode!)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var seenSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenBarcodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var vReq in incomingVariants)
        {
            var variantName = string.IsNullOrWhiteSpace(vReq.VariantName) ? "Default" : vReq.VariantName.Trim();
            var sku = string.IsNullOrWhiteSpace(vReq.Sku)
                ? GenerateUniqueSku($"{product.Name} {variantName}", existingSkus, seenSkus)
                : vReq.Sku.Trim();

            if (existingSkus.Contains(sku) || !seenSkus.Add(sku))
            {
                return ServiceResult<ProductGroupDto>.Failure($"SKU '{sku}' is already in use.");
            }

            var barcode = string.IsNullOrWhiteSpace(vReq.Barcode) ? sku : vReq.Barcode.Trim();
            if (existingBarcodes.Contains(barcode) || !seenBarcodes.Add(barcode))
            {
                return ServiceResult<ProductGroupDto>.Failure($"Barcode '{barcode}' is already in use.");
            }

            var fullItemName = variantName.Equals("Default", StringComparison.OrdinalIgnoreCase) && incomingVariants.Count == 1
                ? product.Name
                : $"{product.Name} - {variantName}";

            ProductVariant? variant = vReq.Id > 0
                ? product.Variants.FirstOrDefault(v => v.Id == vReq.Id)
                : null;

            if (variant is null)
            {
                // Create ProductItem mirror first so ProductVariant keeps the exact same Id
                // for compatibility with ProductBatches, PurchaseOrderItems, and SaleItems.
                var mirrorItem = new ProductItem
                {
                    Sku = sku,
                    Barcode = barcode,
                    Name = fullItemName,
                    Description = product.Description,
                    CategoryId = product.CategoryId,
                    ProductTypeId = product.ProductTypeId,
                    ReorderLevel = Math.Max(0, vReq.ReorderLevel),
                    GstRate = product.GstRate,
                    HsnCode = product.HsnCode,
                    IsActive = vReq.IsActive && product.IsActive,
                    StorefrontPrice = vReq.StorefrontPrice,
                    CompareAtPrice = vReq.CompareAtPrice,
                    IsPublishedOnline = product.IsPublishedOnline,
                    IsFeatured = product.IsFeatured,
                    IsMarkedOutOfStock = vReq.IsMarkedOutOfStock
                };
                dbContext.ProductItems.Add(mirrorItem);
                await dbContext.SaveChangesAsync(cancellationToken);

                variant = new ProductVariant
                {
                    Id = mirrorItem.Id,
                    CompanyId = companyId,
                    ProductId = product.Id,
                    Sku = sku,
                    Barcode = barcode,
                    VariantName = variantName,
                    ReorderLevel = Math.Max(0, vReq.ReorderLevel),
                    CostPrice = Math.Max(0m, vReq.CostPrice),
                    SellingPrice = Math.Max(0m, vReq.SellingPrice),
                    StorefrontPrice = vReq.StorefrontPrice,
                    CompareAtPrice = vReq.CompareAtPrice,
                    IsDefault = vReq.IsDefault || incomingVariants.Count == 1,
                    IsActive = vReq.IsActive,
                    IsMarkedOutOfStock = vReq.IsMarkedOutOfStock
                };

                if (isNpgsql)
                {
                    await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
                        INSERT INTO "ProductVariants"
                            ("Id", "CompanyId", "ProductId", "Sku", "Barcode", "VariantName", "ReorderLevel",
                             "CostPrice", "SellingPrice", "StorefrontPrice", "CompareAtPrice",
                             "IsDefault", "IsActive", "IsMarkedOutOfStock", "CreatedAt", "UpdatedAt")
                        OVERRIDING SYSTEM VALUE
                        VALUES
                            ({variant.Id}, {variant.CompanyId}, {variant.ProductId}, {variant.Sku}, {variant.Barcode}, {variant.VariantName}, {variant.ReorderLevel},
                             {variant.CostPrice}, {variant.SellingPrice}, {variant.StorefrontPrice}, {variant.CompareAtPrice},
                             {variant.IsDefault}, {variant.IsActive}, {variant.IsMarkedOutOfStock}, {variant.CreatedAt}, {variant.UpdatedAt})
                        """, cancellationToken);
                    dbContext.Attach(variant);
                }
                else
                {
                    dbContext.ProductVariants.Add(variant);
                }
                product.Variants.Add(variant);
            }
            else
            {
                variant.Sku = sku;
                variant.Barcode = barcode;
                variant.VariantName = variantName;
                variant.ReorderLevel = Math.Max(0, vReq.ReorderLevel);
                variant.CostPrice = Math.Max(0m, vReq.CostPrice);
                variant.SellingPrice = Math.Max(0m, vReq.SellingPrice);
                variant.StorefrontPrice = vReq.StorefrontPrice;
                variant.CompareAtPrice = vReq.CompareAtPrice;
                variant.IsDefault = vReq.IsDefault || incomingVariants.Count == 1;
                variant.IsActive = vReq.IsActive;
                variant.IsMarkedOutOfStock = vReq.IsMarkedOutOfStock;
                variant.UpdatedAt = DateTime.UtcNow;

                var mirror = await dbContext.ProductItems.FirstOrDefaultAsync(pi => pi.Id == variant.Id, cancellationToken);
                if (mirror is not null)
                {
                    mirror.Sku = sku;
                    mirror.Barcode = barcode;
                    mirror.Name = fullItemName;
                    mirror.Description = product.Description;
                    mirror.CategoryId = product.CategoryId;
                    mirror.ProductTypeId = product.ProductTypeId;
                    mirror.ReorderLevel = variant.ReorderLevel;
                    mirror.GstRate = product.GstRate;
                    mirror.HsnCode = product.HsnCode;
                    mirror.IsActive = variant.IsActive && product.IsActive;
                    mirror.StorefrontPrice = variant.StorefrontPrice;
                    mirror.CompareAtPrice = variant.CompareAtPrice;
                    mirror.IsPublishedOnline = product.IsPublishedOnline;
                    mirror.IsFeatured = product.IsFeatured;
                    mirror.IsMarkedOutOfStock = variant.IsMarkedOutOfStock;
                    mirror.UpdatedAt = DateTime.UtcNow;
                }
            }

            variant.AttributeValues.Clear();
            foreach (var attrSel in vReq.AttributeValues)
            {
                if (attrSel.AttributeId <= 0 || string.IsNullOrWhiteSpace(attrSel.Value)) continue;
                variant.AttributeValues.Add(new VariantAttributeValue
                {
                    CompanyId = companyId,
                    ProductVariantId = variant.Id,
                    AttributeId = attrSel.AttributeId,
                    AttributeValueId = attrSel.AttributeValueId,
                    Value = attrSel.Value.Trim()
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        if (isNpgsql)
        {
            await dbContext.Database.ExecuteSqlRawAsync("""
                SELECT setval(
                    pg_get_serial_sequence('"ProductVariants"', 'Id'),
                    COALESCE((SELECT MAX("Id") FROM "ProductVariants"), 1),
                    true);
                """, cancellationToken);
        }

        var saved = await GetGroupByIdAsync(product.Id, cancellationToken);
        return ServiceResult<ProductGroupDto>.Success(saved!);
    }

    private static string GenerateUniqueSku(string sourceName, HashSet<string> existing, HashSet<string> seen)
    {
        var words = sourceName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var parts = words
            .Select(w => NonAlphaNumRegex().Replace(w.ToUpperInvariant(), ""))
            .Where(w => w.Length > 0)
            .Take(2)
            .Select(w => w.Length >= 3 ? w[..3] : w)
            .ToList();
        var prefix = parts.Count > 0 ? string.Join("-", parts) : "SKU";

        for (var i = 0; i < 20; i++)
        {
            var candidate = $"{prefix}-{Random.Shared.Next(1000, 9999)}";
            if (!existing.Contains(candidate) && !seen.Contains(candidate))
            {
                return candidate;
            }
        }
        return $"{prefix}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
    }

    private static ProductGroupDto MapToDto(Product p, Dictionary<int, decimal> stockByVariantId) => new()
    {
        Id = p.Id,
        Name = p.Name,
        Description = p.Description,
        CategoryId = p.CategoryId,
        CategoryName = p.Category?.Name ?? string.Empty,
        ProductTypeId = p.ProductTypeId,
        ProductTypeName = p.ProductType?.Name ?? string.Empty,
        TracksSerial = p.ProductType?.TracksSerial ?? false,
        GstRate = p.GstRate,
        HsnCode = p.HsnCode,
        IsActive = p.IsActive,
        IsPublishedOnline = p.IsPublishedOnline,
        IsFeatured = p.IsFeatured,
        Variants = p.Variants
            .OrderBy(v => v.Id)
            .Select(v => new ProductVariantDto
            {
                Id = v.Id,
                ProductId = v.ProductId,
                Sku = v.Sku,
                Barcode = v.Barcode,
                VariantName = v.VariantName,
                ReorderLevel = v.ReorderLevel,
                CostPrice = v.CostPrice,
                SellingPrice = v.SellingPrice,
                StorefrontPrice = v.StorefrontPrice,
                CompareAtPrice = v.CompareAtPrice,
                QuantityInStock = stockByVariantId.GetValueOrDefault(v.Id, 0m),
                IsDefault = v.IsDefault,
                IsActive = v.IsActive,
                IsMarkedOutOfStock = v.IsMarkedOutOfStock,
                AttributeValues = v.AttributeValues.Select(av => new VariantAttributeSelectionDto
                {
                    AttributeId = av.AttributeId,
                    AttributeName = av.Attribute?.Name ?? string.Empty,
                    AttributeValueId = av.AttributeValueId,
                    Value = av.Value
                }).ToList()
            })
            .ToList()
    };
}
