using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Services;

public sealed class StorefrontProductService(
    IProductItemService productItemService,
    IProductComboService productComboService,
    IProductReviewService productReviewService) : IStorefrontProductService
{
    private const string ColorAttributeName = "Color";

    public async Task<StorefrontProductDetailsResponse?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var products = await productItemService.GetPublishedForStorefrontAsync(cancellationToken);
        var product = products.FirstOrDefault(item => item.Id == id);
        if (product is null)
        {
            return null;
        }

        var siblings = products
            .Where(item => item.CategoryId == product.CategoryId
                && StorefrontProductGrouping.NormalizeName(item.Name)
                    == StorefrontProductGrouping.NormalizeName(product.Name))
            .OrderBy(item => item.Id)
            .ToList();
        var siblingIds = siblings.Select(item => item.Id).ToHashSet();

        var relatedProducts = StorefrontProductGrouping
            .Group(products.Where(item => item.CategoryId == product.CategoryId
                && !siblingIds.Contains(item.Id)
                && !item.IsMarkedOutOfStock))
            .OrderByDescending(group => group.LatestCreatedAt)
            .Take(8)
            .Select(StorefrontProductGrouping.ToResponse)
            .ToList();

        var combos = await productComboService.GetActiveOrderedAsync();
        var comboProductIds = combos
            .Where(combo => combo.Items.Any(item => item.ProductItemId == product.Id))
            .SelectMany(combo => combo.Items)
            .Select(item => item.ProductItemId)
            .Where(productId => productId != product.Id)
            .ToHashSet();

        var completeYourLook = comboProductIds.Count > 0
            ? StorefrontProductGrouping
                .Group(products.Where(item => comboProductIds.Contains(item.Id) && !item.IsMarkedOutOfStock))
            : StorefrontProductGrouping
                .Group(products.Where(item => item.CategoryId != product.CategoryId && !item.IsMarkedOutOfStock))
                .OrderByDescending(group => group.LatestCreatedAt)
                .Take(4);

        var variants = siblings.Select(item => new StorefrontProductVariantResponse(
            item.Id,
            item.Name,
            item.AttributeValues.FirstOrDefault(attribute =>
                    attribute.AttributeName.Equals(ColorAttributeName, StringComparison.OrdinalIgnoreCase))
                ?.Value is { Length: > 0 } color
                    ? color
                    : item.Name,
            item.Id == product.Id)).ToList();

        var reviews = await productReviewService.GetApprovedForProductAsync(id);

        return new StorefrontProductDetailsResponse(
            product.Id,
            product.Name,
            product.Description,
            product.CategoryName,
            product.Images.Select(image => image.Url).ToList(),
            product.StorefrontPrice,
            product.CompareAtPrice,
            product.QuantityInStock,
            product.IsOutOfStock,
            product.AttributeValues
                .Select(attribute => new StorefrontProductAttributeResponse(attribute.AttributeName, attribute.Value))
                .ToList(),
            siblings.Count > 1 ? variants : [],
            reviews.Select(review => new StorefrontProductReviewResponse(
                review.CustomerName,
                review.Rating,
                review.Comment,
                new DateTimeOffset(DateTime.SpecifyKind(review.CreatedAt, DateTimeKind.Utc))))
                .ToList(),
            relatedProducts,
            completeYourLook.Select(StorefrontProductGrouping.ToResponse).ToList());
    }
}
