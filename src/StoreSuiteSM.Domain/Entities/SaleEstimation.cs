using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Domain.Entities;

public class SaleEstimation : BaseEntity
{
    public string EstimateNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime EstimateDate { get; set; } = DateTime.UtcNow;

    public EstimationStatus Status { get; set; } = EstimationStatus.Open;

    // Set once this estimate is converted into a real Sale - the one and only point stock
    // actually gets decremented. Never set for an Open estimate.
    public int? ConvertedSaleId { get; set; }
    public Sale? ConvertedSale { get; set; }

    public ICollection<SaleEstimationItem> Items { get; set; } = new List<SaleEstimationItem>();

    public decimal DeliveryCharge { get; set; }

    public decimal TotalAmount => Items.Sum(i => i.LineTotal);
    private decimal SubtotalWithDelivery => TotalAmount + DeliveryCharge;
    public decimal RoundOffAmount => Math.Round(SubtotalWithDelivery, MidpointRounding.AwayFromZero) - SubtotalWithDelivery;
    public decimal GrandTotal => SubtotalWithDelivery + RoundOffAmount;
}
