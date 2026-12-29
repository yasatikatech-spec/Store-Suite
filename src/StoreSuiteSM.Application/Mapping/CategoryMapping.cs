using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class CategoryMapping
{
    public static CategoryDto ToDto(this Category entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        Description = entity.Description,
        ImageUrl = entity.ImageUrl,
        IsActive = entity.IsActive,
        ProductTypeId = entity.ProductTypeId,
        ProductTypeName = entity.ProductType?.Name ?? string.Empty,
        ProductItemCount = entity.ProductItems.Count,
        ParentCategoryId = entity.ParentCategoryId,
        ParentCategoryName = entity.ParentCategory?.Name,
        SubcategoryCount = entity.Subcategories.Count
    };
}
