namespace StoreSuiteSM.Api.Contracts;

/// <summary>A public product attribute displayed on a storefront details page.</summary>
public sealed record StorefrontProductAttributeResponse(string Name, string? Value);

/// <summary>A color or style option for the selected storefront product.</summary>
public sealed record StorefrontProductVariantResponse(
    int Id,
    string Name,
    string ColorValue,
    bool IsSelected);

/// <summary>An approved customer review shown on a storefront product page.</summary>
public sealed record StorefrontProductReviewResponse(
    string CustomerName,
    int Rating,
    string Comment,
    DateTimeOffset CreatedAt);

/// <summary>Detailed storefront product information and related recommendations.</summary>
public sealed record StorefrontProductDetailsResponse(
    int Id,
    string Name,
    string? Description,
    string CategoryName,
    IReadOnlyList<string> ImageUrls,
    decimal? Price,
    decimal? CompareAtPrice,
    decimal QuantityInStock,
    bool IsOutOfStock,
    IReadOnlyList<StorefrontProductAttributeResponse> Attributes,
    IReadOnlyList<StorefrontProductVariantResponse> Variants,
    IReadOnlyList<StorefrontProductReviewResponse> Reviews,
    IReadOnlyList<StorefrontProductResponse> RelatedProducts,
    IReadOnlyList<StorefrontProductResponse> CompleteYourLook);
