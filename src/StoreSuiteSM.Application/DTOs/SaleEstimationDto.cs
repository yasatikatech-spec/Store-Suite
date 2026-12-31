using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.DTOs;

public class SaleEstimationDto
{
    public int Id { get; set; }
    public string EstimateNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime EstimateDate { get; set; }

    public decimal TotalAmount { get; set; }
    public decimal DeliveryCharge { get; set; }
    public decimal RoundOffAmount { get; set; }
    public decimal GrandTotal { get; set; }

    public EstimationStatus Status { get; set; }
    public int? ConvertedSaleId { get; set; }
    public string? ConvertedSaleInvoiceNumber { get; set; }

    public List<SaleEstimationItemDto> Items { get; set; } = new();
}

public class SaleEstimationItemDto
{
    public int Id { get; set; }
    public int ProductBatchId { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public string ProductItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }
    public decimal LineTotal { get; set; }
    public string ProductTypeName { get; set; } = string.Empty;
    public List<ProductAttributeValueDto> AttributeValues { get; set; } = new();
}
