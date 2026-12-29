namespace StoreSuiteSM.Domain.Entities;

public class ProductBatch : BaseEntity
{
    public int ProductItemId { get; set; }
    public ProductItem ProductItem { get; set; } = null!;

    public int PurchaseOrderItemId { get; set; }
    public PurchaseOrderItem PurchaseOrderItem { get; set; } = null!;

    public string BatchNumber { get; set; } = string.Empty;

    public int QuantityPurchased { get; set; }
    public int QuantityRemaining { get; set; }

    public decimal CostPrice { get; set; }
    public decimal DeliveryCharge { get; set; }
    public decimal OtherCharge { get; set; }
    public decimal UnitPrice { get; set; }

    public DateTime PurchaseDate { get; set; }

    public ICollection<SaleItem> SaleItems { get; set; } = new List<SaleItem>();
}
