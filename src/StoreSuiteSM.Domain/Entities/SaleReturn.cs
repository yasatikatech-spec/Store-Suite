using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Domain.Entities;

// One row per return/exchange transaction against a Sale - append-only, like PartnerWithdrawal/
// PartnerSettlement/Expense. The original Sale/SaleItem rows are never mutated; this records what
// came back on top of them, so the invoice always shows what was originally sold.
public class SaleReturn : BaseEntity
{
    public int SaleId { get; set; }
    public Sale Sale { get; set; } = null!;

    public DateTime ReturnDate { get; set; } = DateTime.UtcNow;
    public string? Reason { get; set; }

    // Return vs Exchange is purely a reporting/labeling distinction - an Exchange's "new items"
    // are just additional SaleItem rows on the same Sale, not tracked here.
    public SaleReturnType Type { get; set; } = SaleReturnType.Return;

    // Admin-editable, defaults to the returned items' original price - can be set lower than that
    // (an implicit restocking fee: the difference stays as retained profit, see
    // PartnerFinanceService.ComputeReturnedCostAndProfitByPartner).
    public decimal RefundAmount { get; set; }
    public PaymentMethod RefundMethod { get; set; } = PaymentMethod.Cash;

    // Exchange only - the priced total of the new SaleItem rows added alongside this return
    // (0 for a plain Return). Persisted here since those new SaleItems carry no back-reference to
    // this SaleReturn, so it couldn't otherwise be reconstructed later for reporting.
    public decimal NewItemsTotal { get; set; }

    public ICollection<SaleReturnItem> Items { get; set; } = new List<SaleReturnItem>();
}
