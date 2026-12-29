using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Api.Services;

internal static class StorefrontProductGrouping
{
    public static IEnumerable<StorefrontProductGroup> Group(IEnumerable<ProductItemDto> products) =>
        products
            .GroupBy(product => (product.CategoryId, Key: NormalizeName(product.Name)))
            .Select(group =>
            {
                var variants = group.OrderBy(product => product.Id).ToList();
                var representative = variants[0];
                var minPrice = variants.Min(product => product.StorefrontPrice);
                var compareAtPrice = representative.CompareAtPrice;
                var hasDiscount = compareAtPrice.HasValue
                    && minPrice.HasValue
                    && compareAtPrice > minPrice;

                return new StorefrontProductGroup(
                    representative.Id,
                    representative.Name,
                    representative.Images.Select(image => image.Url).ToList(),
                    minPrice,
                    variants.Max(product => product.StorefrontPrice),
                    compareAtPrice,
                    variants.Count,
                    variants.All(product => product.IsOutOfStock),
                    variants.Any(product => product.IsFeatured),
                    variants.Max(product => product.CreatedAt),
                    hasDiscount
                        ? (int)Math.Round((compareAtPrice!.Value - minPrice!.Value) / compareAtPrice.Value * 100)
                        : null);
            });

    public static StorefrontProductResponse ToResponse(StorefrontProductGroup product) =>
        new(
            product.RepresentativeId,
            product.Name,
            product.ImageUrls,
            product.MinPrice,
            product.MaxPrice,
            product.CompareAtPrice,
            product.VariantCount,
            product.IsOutOfStock,
            product.IsFeatured,
            (DateTime.UtcNow - product.LatestCreatedAt).TotalDays <= 30,
            product.DiscountPercent);

    public static string NormalizeName(string name) => name.Trim().ToLowerInvariant();
}

internal sealed record StorefrontProductGroup(
    int RepresentativeId,
    string Name,
    IReadOnlyList<string> ImageUrls,
    decimal? MinPrice,
    decimal? MaxPrice,
    decimal? CompareAtPrice,
    int VariantCount,
    bool IsOutOfStock,
    bool IsFeatured,
    DateTime LatestCreatedAt,
    int? DiscountPercent);
