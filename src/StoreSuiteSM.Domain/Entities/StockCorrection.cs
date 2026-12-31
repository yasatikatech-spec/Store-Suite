namespace StoreSuiteSM.Domain.Entities;

// One row per manual stock adjustment against a batch (damage, stocktake discrepancy, data-entry
// fix) - append-only, same shape as SaleReturn/PartnerWithdrawal. The batch's own
// QuantityRemaining is still the live count; this just records why/when it changed outside the
// normal Purchase/Sale/Return flow, and is what lets Stock Ledger reconstruct the movement (the
// ledger has no dedicated table of its own - see ReportService.GetStockLedgerAsync).
public class StockCorrection : BaseEntity
{
    public int ProductBatchId { get; set; }
    public ProductBatch ProductBatch { get; set; } = null!;

    public DateTime CorrectionDate { get; set; } = DateTime.UtcNow;

    // Signed: positive = found extra stock, negative = damaged/lost/miscounted.
    public decimal QuantityDelta { get; set; }

    // Required (unlike SaleReturn.Reason, which is optional) - a correction has no other
    // supporting evidence like an invoice, so this is the only accountability for it.
    public string Reason { get; set; } = string.Empty;
}
