namespace StoreSuiteSM.Domain.Entities;

public class Product : BaseEntity, ICompanyScoped
{
    public int CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int ProductTypeId { get; set; }
    public ProductType ProductType { get; set; } = null!;

    public decimal GstRate { get; set; }
    public string? HsnCode { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsPublishedOnline { get; set; }
    public bool IsFeatured { get; set; }

    public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
}
