using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class ProductItemMapping
{
    public static ProductItemDto ToDto(this ProductItem entity)
    {
        var quantityInStock = entity.Batches.Sum(b => b.QuantityRemaining);

        return new ProductItemDto
        {
            Id = entity.Id,
            Sku = entity.Sku,
            Barcode = entity.Barcode,
            Name = entity.Name,
            Description = entity.Description,
            CategoryId = entity.CategoryId,
            CategoryName = entity.Category?.Name ?? string.Empty,
            ProductTypeId = entity.ProductTypeId,
            ProductTypeName = entity.ProductType?.Name ?? string.Empty,
            AttributeValues = entity.AttributeValues.ToAttributeValueDtos(),
            ReorderLevel = entity.ReorderLevel,
            GstRate = entity.GstRate,
            HsnCode = entity.HsnCode,
            IsActive = entity.IsActive,
            QuantityInStock = quantityInStock,
            IsBelowReorderLevel = quantityInStock <= entity.ReorderLevel,
            IsMarkedOutOfStock = entity.IsMarkedOutOfStock,
            Images = entity.Images.OrderBy(i => i.DisplayOrder)
                .Select(i => new ProductImageDto { Url = i.ImageUrl, Description = i.Description })
                .ToList(),
            StorefrontPrice = entity.StorefrontPrice,
            CompareAtPrice = entity.CompareAtPrice,
            IsPublishedOnline = entity.IsPublishedOnline,
            IsFeatured = entity.IsFeatured,
            CreatedAt = entity.CreatedAt
        };
    }

    public static List<ProductAttributeValueDto> ToAttributeValueDtos(this IEnumerable<ProductItemAttributeValue> values) =>
        values
            .OrderBy(v => v.ProductTypeAttribute.DisplayOrder)
            .Select(v => new ProductAttributeValueDto
            {
                ProductTypeAttributeId = v.ProductTypeAttributeId,
                AttributeName = v.ProductTypeAttribute.Name,
                DataType = v.ProductTypeAttribute.DataType,
                IsRequired = v.ProductTypeAttribute.IsRequired,
                Value = v.Value
            })
            .ToList();
}
