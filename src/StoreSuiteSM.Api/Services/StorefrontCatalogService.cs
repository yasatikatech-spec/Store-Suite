using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Services;

public sealed class StorefrontCatalogService(
    IProductItemService productItemService,
    ICategoryService categoryService) : IStorefrontCatalogService
{
    private const int PageSize = 24;
    private const string Newest = "newest";
    private const string PriceLow = "price-low";
    private const string PriceHigh = "price-high";
    private const string Popular = "popular";

    public async Task<StorefrontCatalogResponse> GetCatalogAsync(
        string? searchTerm,
        int? categoryId,
        decimal? minPrice,
        decimal? maxPrice,
        bool? inStock,
        string? sort,
        int page,
        CancellationToken cancellationToken)
    {
        var sortBy = sort is PriceLow or PriceHigh or Popular or Newest ? sort : Newest;
        page = Math.Max(1, page);

        var allProducts = await productItemService.GetPublishedForStorefrontAsync(cancellationToken);
        var allCategories = await categoryService.GetAllAsync(cancellationToken);

        var categoryIdsWithProducts = allProducts.Select(product => product.CategoryId).ToHashSet();
        var topLevelIdsWithProducts = allCategories
            .Where(category => category.ParentCategoryId is null)
            .Where(category => categoryIdsWithProducts.Contains(category.Id)
                || allCategories.Any(subcategory =>
                    subcategory.ParentCategoryId == category.Id
                    && categoryIdsWithProducts.Contains(subcategory.Id)))
            .Select(category => category.Id)
            .ToHashSet();

        var selectedCategory = categoryId.HasValue
            ? allCategories.FirstOrDefault(category => category.Id == categoryId.Value)
            : null;

        IEnumerable<ProductItemDto> filtered = allProducts;

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            filtered = filtered.Where(product =>
                product.Name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                || product.Sku.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                || product.CategoryName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));
        }

        if (selectedCategory is not null)
        {
            var categoryIdsInScope = new HashSet<int> { selectedCategory.Id };
            if (selectedCategory.ParentCategoryId is null)
            {
                foreach (var subcategory in allCategories.Where(category =>
                    category.ParentCategoryId == selectedCategory.Id))
                {
                    categoryIdsInScope.Add(subcategory.Id);
                }
            }

            filtered = filtered.Where(product => categoryIdsInScope.Contains(product.CategoryId));
        }

        var chipParent = selectedCategory?.ParentCategoryId is not null
            ? allCategories.FirstOrDefault(category => category.Id == selectedCategory.ParentCategoryId)
            : selectedCategory;
        var parentCategory = selectedCategory?.ParentCategoryId is not null
            ? allCategories.FirstOrDefault(category => category.Id == selectedCategory.ParentCategoryId)
            : null;

        IEnumerable<StorefrontProductGroup> grouped = StorefrontProductGrouping.Group(filtered);

        if (minPrice.HasValue)
        {
            grouped = grouped.Where(product => product.MinPrice >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            grouped = grouped.Where(product => product.MinPrice <= maxPrice.Value);
        }

        if (inStock is true)
        {
            grouped = grouped.Where(product => !product.IsOutOfStock);
        }

        grouped = sortBy switch
        {
            PriceLow => grouped.OrderBy(product => product.MinPrice),
            PriceHigh => grouped.OrderByDescending(product => product.MinPrice),
            Popular => grouped.OrderByDescending(product => product.IsFeatured)
                .ThenByDescending(product => product.LatestCreatedAt),
            _ => grouped.OrderByDescending(product => product.LatestCreatedAt)
        };

        var groupedProducts = grouped.ToList();
        var products = groupedProducts
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(StorefrontProductGrouping.ToResponse)
            .ToList();

        var hasSelection = categoryId.HasValue
            || !string.IsNullOrEmpty(searchTerm)
            || minPrice.HasValue
            || maxPrice.HasValue
            || inStock is true
            || sortBy != Newest
            || page > 1;

        return new StorefrontCatalogResponse(
            allCategories
                .Where(category => category.IsActive
                    && category.ParentCategoryId is null
                    && topLevelIdsWithProducts.Contains(category.Id))
                .OrderBy(category => category.Name)
                .Select(category => new CategoryTileResponse(
                    category.Id, category.Name, category.ImageUrl, categoryId == category.Id))
                .ToList(),
            chipParent is not null
                ? allCategories
                    .Where(category => category.IsActive && category.ParentCategoryId == chipParent.Id)
                    .OrderBy(category => category.Name)
                    .Select(category => new CategoryTileResponse(
                        category.Id, category.Name, category.ImageUrl, categoryId == category.Id))
                    .ToList()
                : [],
            selectedCategory?.Name,
            categoryId,
            parentCategory?.Name,
            parentCategory?.Id,
            chipParent?.Name,
            searchTerm,
            minPrice,
            maxPrice,
            inStock is true,
            sortBy,
            products,
            page,
            PageSize,
            groupedProducts.Count,
            (int)Math.Ceiling(groupedProducts.Count / (double)PageSize),
            hasSelection);
    }

}
