namespace StoreSuiteSM.Application.DTOs.Reports;

/// <summary>One quantity-changing event for a single product's stock, reconstructed on the fly from
/// PurchaseOrderItem (batch creation), SaleItem, and SaleReturnItem - there's no dedicated
/// stock-movement log table, so this is derived the same way PartnerFinanceService.BuildLedgerEntries
/// derives a partner's transaction history from Sales/PurchaseOrders/SaleReturns.</summary>
public class StockLedgerEntryDto
{
    public DateTime Date { get; set; }

    /// <summary>Tie-breaker only, same reasoning as PartnerLedgerEntryDto.CreatedAt - a Purchase
    /// Order/Sale/Return date comes from a plain date picker (defaults to midnight), so same-day
    /// entries need real timestamp precision to sort in the order they actually happened.</summary>
    public DateTime CreatedAt { get; set; }

    public string Type { get; set; } = string.Empty;
    public string BatchNumber { get; set; } = string.Empty;

    /// <summary>The Purchase Order number or Sale invoice number this movement is tied to.</summary>
    public string Reference { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>Signed: positive for stock coming in (purchase received, a return), negative for
    /// stock going out (a sale, including an exchange's new-item leg).</summary>
    public decimal Quantity { get; set; }

    public decimal RunningQuantity { get; set; }
}
