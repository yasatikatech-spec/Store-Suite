namespace StoreSuiteSM.Domain.Entities;

public class ProductType : BaseEntity
{
    public int CompanyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Unit { get; set; } = "Piece";
    public bool TracksStock { get; set; } = true;
    public bool AllowsDecimalQuantity { get; set; }
    public bool TracksSerial { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<ProductTypeAttribute> Attributes { get; set; } = new List<ProductTypeAttribute>();
}
