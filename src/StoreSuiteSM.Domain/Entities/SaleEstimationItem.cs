namespace StoreSuiteSM.Domain.Entities;

public class SaleEstimationItem : BaseEntity
{
    public int EstimationId { get; set; }
    public SaleEstimation Estimation { get; set; } = null!;

    public int ProductBatchId { get; set; }
    public ProductBatch ProductBatch { get; set; } = null!;

    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }

    public decimal LineTotal => Quantity * UnitPrice - Discount;
}
