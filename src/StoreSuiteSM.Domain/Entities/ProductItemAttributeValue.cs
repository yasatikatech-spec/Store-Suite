namespace StoreSuiteSM.Domain.Entities;

public class ProductItemAttributeValue : BaseEntity
{
    public int ProductItemId { get; set; }
    public ProductItem ProductItem { get; set; } = null!;

    public int ProductTypeAttributeId { get; set; }
    public ProductTypeAttribute ProductTypeAttribute { get; set; } = null!;

    public string? Value { get; set; }
}
