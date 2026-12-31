namespace StoreSuiteSM.Domain.Entities;

public class PurchaseOrderItem : BaseEntity
{
    public int PurchaseOrderId { get; set; }
    public PurchaseOrder PurchaseOrder { get; set; } = null!;

    public int ProductItemId { get; set; }
    public ProductItem ProductItem { get; set; } = null!;

    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal GstRate { get; set; }
    public decimal TaxAmount { get; set; }

    /// <summary>Carried from Create/Excel-import time so the Receive page can pre-fill these
    /// instead of the admin re-typing them from scratch. Null when not supplied at creation
    /// (e.g. manual entry) - Receive falls back to its existing defaults in that case.</summary>
    public decimal? SellingPrice { get; set; }
    public decimal? DeliveryCharge { get; set; }
    public decimal? OtherCharge { get; set; }

    public ProductBatch? Batch { get; set; }

    public decimal LineTotal => Quantity * UnitCost;
}
