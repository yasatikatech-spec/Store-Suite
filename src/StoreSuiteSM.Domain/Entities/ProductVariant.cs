namespace StoreSuiteSM.Domain.Entities;

public class ProductVariant : BaseEntity, ICompanyScoped
{
    public int CompanyId { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public string Sku { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string VariantName { get; set; } = "Default";

    public int ReorderLevel { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal? StorefrontPrice { get; set; }
    public decimal? CompareAtPrice { get; set; }

    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsMarkedOutOfStock { get; set; }

    public ICollection<VariantAttributeValue> AttributeValues { get; set; } = new List<VariantAttributeValue>();
    public ICollection<VariantSerial> Serials { get; set; } = new List<VariantSerial>();
}
