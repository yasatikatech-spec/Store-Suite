namespace StoreSuiteSM.Domain.Entities;

public class Category : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;

    public int ProductTypeId { get; set; }
    public ProductType ProductType { get; set; } = null!;

    // Null = top-level category. Only one level of nesting is supported (a subcategory cannot
    // itself have subcategories) - enforced in CategoryService, not at the DB level.
    public int? ParentCategoryId { get; set; }
    public Category? ParentCategory { get; set; }
    public ICollection<Category> Subcategories { get; set; } = new List<Category>();

    public ICollection<ProductItem> ProductItems { get; set; } = new List<ProductItem>();
}
