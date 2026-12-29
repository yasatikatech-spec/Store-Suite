using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Services;

public sealed class StorefrontContentService(
    IProductItemService productItemService,
    ICategoryService categoryService,
    IStoreSettingsService storeSettingsService,
    IBannerService bannerService,
    IProductReviewService reviewService,
    IProductComboService comboService,
    ICustomerFeedbackPhotoService feedbackPhotoService) : IStorefrontContentService
{
    public async Task<StorefrontPublicSettingsResponse> GetPublicSettingsAsync(
        CancellationToken cancellationToken) =>
        ToPublicSettings(await storeSettingsService.GetAsync(cancellationToken));

    public async Task<StorefrontHomeResponse> GetHomeAsync(CancellationToken cancellationToken)
    {
        var products = await productItemService.GetPublishedForStorefrontAsync(cancellationToken);
        var categories = await categoryService.GetAllAsync(cancellationToken);
        var settings = await storeSettingsService.GetAsync(cancellationToken);
        var categoryIdsWithProducts = products.Select(product => product.CategoryId).ToHashSet();
        var categoriesWithProducts = categories
            .Where(category => category.IsActive && category.ParentCategoryId is null)
            .Where(category => categoryIdsWithProducts.Contains(category.Id)
                || categories.Any(subcategory =>
                    subcategory.ParentCategoryId == category.Id
                    && categoryIdsWithProducts.Contains(subcategory.Id)))
            .OrderBy(category => category.Name)
            .Select(category => new CategoryTileResponse(
                category.Id,
                category.Name,
                category.ImageUrl,
                false))
            .ToList();

        var groupedProducts = StorefrontProductGrouping.Group(products).ToList();
        var combos = (await comboService.GetActiveOrderedAsync()).Take(4).Select(ToComboResponse).ToList();
        var feedbackPhotos = await feedbackPhotoService.GetFeaturedAsync(16);
        var testimonials = await reviewService.GetFeaturedForHomeAsync(6);
        var discountPercent = groupedProducts
            .Where(product => product.DiscountPercent.HasValue)
            .Select(product => product.DiscountPercent)
            .DefaultIfEmpty(null)
            .Max();

        return new StorefrontHomeResponse(
            ToPublicSettings(settings),
            (await bannerService.GetActiveOrderedAsync())
                .Select(banner => new StorefrontBannerResponse(banner.ImageUrl, banner.LinkUrl))
                .ToList(),
            categoriesWithProducts,
            ParseOccasionTiles(settings.OccasionTiles, categories),
            groupedProducts
                .Where(product => !product.IsOutOfStock)
                .OrderByDescending(product => product.LatestCreatedAt)
                .Take(6)
                .Select(StorefrontProductGrouping.ToResponse)
                .ToList(),
            StorefrontProductGrouping.Group(products.Where(product => product.IsFeatured))
                .Take(6)
                .Select(StorefrontProductGrouping.ToResponse)
                .ToList(),
            testimonials.Select(review => new StorefrontTestimonialResponse(
                review.ProductName,
                review.CustomerName,
                review.Rating,
                review.Comment,
                new DateTimeOffset(DateTime.SpecifyKind(review.CreatedAt, DateTimeKind.Utc))))
                .ToList(),
            feedbackPhotos.Select(photo => new StorefrontFeedbackPhotoResponse(
                photo.ImageUrl,
                photo.CustomerName,
                photo.Rating,
                new DateTimeOffset(DateTime.SpecifyKind(photo.CreatedAt, DateTimeKind.Utc))))
                .ToList(),
            combos,
            discountPercent,
            products
                .OrderByDescending(product => product.CreatedAt)
                .SelectMany(product => product.Images.Take(1))
                .Select(image => image.Url)
                .Take(6)
                .ToList());
    }

    public async Task<IReadOnlyList<StorefrontComboResponse>> GetCombosAsync() =>
        (await comboService.GetActiveOrderedAsync()).Select(ToComboResponse).ToList();

    public async Task<StorefrontComboResponse?> GetComboAsync(int id)
    {
        var combo = await comboService.GetByIdAsync(id);
        return combo is null || !combo.IsActive ? null : ToComboResponse(combo);
    }

    public async Task<IReadOnlyList<StorefrontProductResponse>> GetOffersAsync(
        CancellationToken cancellationToken)
    {
        var products = await productItemService.GetPublishedForStorefrontAsync(cancellationToken);
        return StorefrontProductGrouping.Group(products
                .Where(product => product.CompareAtPrice.HasValue
                    && product.StorefrontPrice.HasValue
                    && product.CompareAtPrice > product.StorefrontPrice))
            .Where(product => product.DiscountPercent.HasValue)
            .OrderByDescending(product => product.DiscountPercent)
            .Select(StorefrontProductGrouping.ToResponse)
            .ToList();
    }

    private static StorefrontComboResponse ToComboResponse(ProductComboDto combo) =>
        new(
            combo.Id,
            combo.Name,
            combo.Description,
            combo.ImageUrl,
            combo.ComboPrice,
            combo.StandaloneTotal,
            combo.Savings,
            combo.Items.Select(item => new StorefrontComboItemResponse(
                item.Id,
                item.ProductItemId,
                item.ProductName,
                item.ProductImageUrl,
                item.Quantity,
                item.StandaloneUnitPrice,
                item.Alternatives.Select(alternative => new StorefrontComboAlternativeResponse(
                    alternative.ProductItemId,
                    alternative.ProductName,
                    alternative.ProductImageUrl,
                    alternative.StandaloneUnitPrice,
                    alternative.PriceAdjustment))
                    .ToList()))
                .ToList());

    private static StorefrontPublicSettingsResponse ToPublicSettings(StoreSettingsDto settings) =>
        new(
            settings.StoreName,
            settings.StoreTagline,
            settings.LogoUrl,
            settings.WhatsAppBusinessNumber,
            settings.Address,
            settings.Email,
            settings.BusinessHours,
            settings.HeroEyebrow,
            settings.HeroHeadline,
            settings.HeroSubtext,
            settings.HeroButtonText,
            settings.HeroButtonLink,
            settings.HeroImageUrl,
            settings.AboutTitle,
            settings.AboutBody,
            settings.AboutImageUrl,
            settings.InstagramUrl,
            settings.FacebookUrl,
            settings.YoutubeUrl,
            settings.ShippingInfo,
            settings.ReturnsInfo,
            settings.CareInstructions);

    private static IReadOnlyList<CategoryTileResponse> ParseOccasionTiles(
        string? configuration,
        IReadOnlyList<CategoryDto> categories)
    {
        if (string.IsNullOrWhiteSpace(configuration))
        {
            return [];
        }

        var tiles = new List<CategoryTileResponse>();
        foreach (var line in configuration.Split(
            '\n',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split(':', 2);
            if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[1]))
            {
                continue;
            }

            var category = categories.FirstOrDefault(candidate =>
                candidate.IsActive
                && string.Equals(candidate.Name, parts[0].Trim(), StringComparison.OrdinalIgnoreCase));
            if (category is not null)
            {
                tiles.Add(new CategoryTileResponse(
                    category.Id,
                    parts[1].Trim(),
                    category.ImageUrl,
                    false));
            }
        }

        return tiles;
    }
}
