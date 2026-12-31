namespace StoreSuiteSM.Application.DTOs;

public class ProductBatchDto
{
    public int Id { get; set; }
    public int ProductItemId { get; set; }
    public string ProductItemSku { get; set; } = string.Empty;
    public string? ProductBarcode { get; set; }
    public string ProductItemName { get; set; } = string.Empty;
    public decimal GstRate { get; set; }
    public string ProductTypeName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }

    public string BatchNumber { get; set; } = string.Empty;
    public decimal QuantityPurchased { get; set; }
    public decimal QuantityRemaining { get; set; }
    public decimal CostPrice { get; set; }
    public decimal DeliveryCharge { get; set; }
    public decimal OtherCharge { get; set; }
    public decimal UnitPrice { get; set; }
    public DateTime PurchaseDate { get; set; }
}
