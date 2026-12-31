using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class ProductTypeMapping
{
    public static ProductTypeDto ToDto(this ProductType entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        Unit = entity.Unit,
        TracksStock = entity.TracksStock,
        AllowsDecimalQuantity = entity.AllowsDecimalQuantity,
        IsActive = entity.IsActive,
        Attributes = entity.Attributes
            .OrderBy(a => a.DisplayOrder)
            .Select(a => a.ToDto())
            .ToList()
    };

    public static ProductTypeAttributeDto ToDto(this ProductTypeAttribute entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        DataType = entity.DataType,
        IsRequired = entity.IsRequired,
        IsVariant = entity.IsVariant,
        DisplayOrder = entity.DisplayOrder,
        DefaultValue = entity.DefaultValue
    };
}
