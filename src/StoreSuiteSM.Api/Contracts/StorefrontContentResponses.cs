namespace StoreSuiteSM.Api.Contracts;

/// <summary>Public store settings used by the storefront landing and contact pages.</summary>
public sealed record StorefrontPublicSettingsResponse(
    string? StoreName,
    string? StoreTagline,
    string? LogoUrl,
    string? WhatsAppBusinessNumber,
    string? Address,
    string? Email,
    string? BusinessHours,
    string? HeroEyebrow,
    string? HeroHeadline,
    string? HeroSubtext,
    string? HeroButtonText,
    string? HeroButtonLink,
    string? HeroImageUrl,
    string? AboutTitle,
    string? AboutBody,
    string? AboutImageUrl,
    string? InstagramUrl,
    string? FacebookUrl,
    string? YoutubeUrl,
    string? ShippingInfo,
    string? ReturnsInfo,
    string? CareInstructions);

/// <summary>A published banner displayed on the storefront.</summary>
public sealed record StorefrontBannerResponse(string ImageUrl, string? LinkUrl);

/// <summary>An approved customer testimonial shown on the storefront landing page.</summary>
public sealed record StorefrontTestimonialResponse(
    string ProductName,
    string CustomerName,
    int Rating,
    string Comment,
    DateTimeOffset CreatedAt);

/// <summary>A customer photo featured on the storefront.</summary>
public sealed record StorefrontFeedbackPhotoResponse(
    string ImageUrl,
    string? CustomerName,
    int? Rating,
    DateTimeOffset CreatedAt);

/// <summary>A product included in a storefront combo.</summary>
public sealed record StorefrontComboItemResponse(
    int Id,
    int ProductItemId,
    string ProductName,
    string? ProductImageUrl,
    decimal Quantity,
    decimal StandaloneUnitPrice,
    IReadOnlyList<StorefrontComboAlternativeResponse> Alternatives);

/// <summary>A customer-selectable replacement product in a combo slot.</summary>
public sealed record StorefrontComboAlternativeResponse(
    int ProductItemId,
    string ProductName,
    string? ProductImageUrl,
    decimal StandaloneUnitPrice,
    decimal PriceAdjustment);

/// <summary>A curated bundle available for storefront purchase.</summary>
public sealed record StorefrontComboResponse(
    int Id,
    string Name,
    string? Description,
    string? ImageUrl,
    decimal ComboPrice,
    decimal StandaloneTotal,
    decimal Savings,
    IReadOnlyList<StorefrontComboItemResponse> Items);

/// <summary>Curated landing-page content for the storefront.</summary>
public sealed record StorefrontHomeResponse(
    StorefrontPublicSettingsResponse Settings,
    IReadOnlyList<StorefrontBannerResponse> Banners,
    IReadOnlyList<CategoryTileResponse> FeaturedCategories,
    IReadOnlyList<CategoryTileResponse> OccasionTiles,
    IReadOnlyList<StorefrontProductResponse> NewArrivals,
    IReadOnlyList<StorefrontProductResponse> Bestsellers,
    IReadOnlyList<StorefrontTestimonialResponse> Testimonials,
    IReadOnlyList<StorefrontFeedbackPhotoResponse> FeedbackPhotos,
    IReadOnlyList<StorefrontComboResponse> Combos,
    int? MaxDiscountPercent,
    IReadOnlyList<string> SocialGridImageUrls);
