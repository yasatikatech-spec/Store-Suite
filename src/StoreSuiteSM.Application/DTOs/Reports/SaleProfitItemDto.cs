namespace StoreSuiteSM.Application.DTOs.Reports;

public class SaleProfitItemDto
{
    public int SaleItemId { get; set; }
    public string ProductItemName { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Revenue { get; set; }
    public decimal Cost { get; set; }
    public decimal Profit => Revenue - Cost;
    public string? PurchaseOrderNumber { get; set; }
    public List<PartnerProfitShareDto> PartnerShares { get; set; } = new();
}
