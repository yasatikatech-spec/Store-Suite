namespace StoreSuiteSM.Api.Contracts;

/// <summary>Category tile displayed in the storefront catalog.</summary>
public sealed record CategoryTileResponse(
    int Id,
    string Name,
    string? ImageUrl,
    bool IsSelected);

/// <summary>A storefront product card representing one or more product variants.</summary>
public sealed record StorefrontProductResponse(
    int RepresentativeId,
    string Name,
    IReadOnlyList<string> ImageUrls,
    decimal? MinPrice,
    decimal? MaxPrice,
    decimal? CompareAtPrice,
    int VariantCount,
    bool IsOutOfStock,
    bool IsFeatured,
    bool IsNew,
    int? DiscountPercent);

/// <summary>Filtered catalog results and the category navigation shown with them.</summary>
public sealed record StorefrontCatalogResponse(
    IReadOnlyList<CategoryTileResponse> Categories,
    IReadOnlyList<CategoryTileResponse> Subcategories,
    string? SelectedCategoryName,
    int? SelectedCategoryId,
    string? ParentCategoryName,
    int? ParentCategoryId,
    string? SubcategoryGroupName,
    string? SearchTerm,
    decimal? MinPrice,
    decimal? MaxPrice,
    bool InStockOnly,
    string SortBy,
    IReadOnlyList<StorefrontProductResponse> Products,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    bool HasSelection);
