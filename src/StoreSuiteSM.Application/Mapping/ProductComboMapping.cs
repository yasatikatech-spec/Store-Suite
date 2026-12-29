using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class ProductComboMapping
{
    public static ProductComboDto ToDto(this ProductCombo entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        Description = entity.Description,
        ImageUrl = entity.ImageUrl,
        ComboPrice = entity.ComboPrice,
        IsActive = entity.IsActive,
        DisplayOrder = entity.DisplayOrder,
        Items = entity.Items.Select(i => new ProductComboItemDto
        {
            Id = i.Id,
            ProductItemId = i.ProductItemId,
            ProductName = i.ProductItem.Name,
            ProductImageUrl = i.ProductItem.Images.OrderBy(img => img.DisplayOrder).FirstOrDefault()?.ImageUrl,
            Quantity = i.Quantity,
            StandaloneUnitPrice = i.ProductItem.StorefrontPrice ?? 0,
            Alternatives = i.Alternatives.Select(a => new ProductComboItemAlternativeDto
            {
                ProductItemId = a.ProductItemId,
                ProductName = a.ProductItem.Name,
                ProductImageUrl = a.ProductItem.Images.OrderBy(img => img.DisplayOrder).FirstOrDefault()?.ImageUrl,
                StandaloneUnitPrice = a.ProductItem.StorefrontPrice ?? 0,
                PriceAdjustment = a.PriceAdjustment
            }).ToList()
        }).ToList()
    };
}
