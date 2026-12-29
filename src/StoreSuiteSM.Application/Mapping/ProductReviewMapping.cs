using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class ProductReviewMapping
{
    public static ProductReviewDto ToDto(this ProductReview entity) => new()
    {
        Id = entity.Id,
        ProductItemId = entity.ProductItemId,
        ProductName = entity.ProductItem.Name,
        CustomerName = entity.CustomerName,
        Rating = entity.Rating,
        Comment = entity.Comment,
        IsApproved = entity.IsApproved,
        IsFeatured = entity.IsFeatured,
        CreatedAt = entity.CreatedAt
    };
}
