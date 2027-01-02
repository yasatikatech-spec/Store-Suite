namespace StoreSuiteSM.Domain.Entities;

public class SaleItem : BaseEntity
{
    public int SaleId { get; set; }
    public Sale Sale { get; set; } = null!;

    public int ProductBatchId { get; set; }
    public ProductBatch ProductBatch { get; set; } = null!;

    public string ItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal UnitCost { get; set; }
    public decimal Discount { get; set; }
    public decimal GstRate { get; set; }
    public decimal TaxAmount { get; set; }

    public decimal LineTotal => Quantity * UnitPrice - Discount;

    // Original Quantity above is never mutated when items are returned - sum this collection to
    // find out how much has already come back (see SaleReturnItem).
    public ICollection<SaleReturnItem> ReturnItems { get; set; } = new List<SaleReturnItem>();
}
