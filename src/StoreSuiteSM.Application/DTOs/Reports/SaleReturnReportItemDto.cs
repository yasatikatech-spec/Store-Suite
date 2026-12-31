using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.DTOs.Reports;

public class SaleReturnReportItemDto
{
    public int SaleReturnId { get; set; }
    public int SaleId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime ReturnDate { get; set; }
    public SaleReturnType Type { get; set; }
    public string? Reason { get; set; }
    public string ItemsSummary { get; set; } = string.Empty;
    public decimal TotalQuantityReturned { get; set; }
    public decimal RefundAmount { get; set; }
    public PaymentMethod RefundMethod { get; set; }

    // Exchange only - 0 for a plain Return.
    public decimal NewItemsTotal { get; set; }

    /// <summary>Positive = customer still owes more; negative = still owed a refund; 0 for a
    /// plain Return. See SaleReturnDto.SettlementAmount - same meaning.</summary>
    public decimal SettlementAmount => NewItemsTotal - RefundAmount;
}
