namespace StoreSuiteSM.Domain.Entities;

public class ProductType : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<ProductTypeAttribute> Attributes { get; set; } = new List<ProductTypeAttribute>();
}
