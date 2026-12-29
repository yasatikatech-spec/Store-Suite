namespace StoreSuiteSM.Application.DTOs;

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; }
    public int ProductTypeId { get; set; }
    public string ProductTypeName { get; set; } = string.Empty;
    public int ProductItemCount { get; set; }

    public int? ParentCategoryId { get; set; }
    public string? ParentCategoryName { get; set; }
    public int SubcategoryCount { get; set; }
    public bool IsSubcategory => ParentCategoryId.HasValue;
}
