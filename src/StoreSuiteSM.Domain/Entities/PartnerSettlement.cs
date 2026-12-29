using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Domain.Entities;

// Records an actual cash payment made directly between two partners to settle an owed amount
// from a personally-paid store expense (see PartnerFinanceService's expense-share split). When
// Source is Self, this is a personal transaction between people and never touches either
// partner's Invested/Profit/Withdrawn balance — it only clears the "owed" figure shown on the
// Settlements page. When Source is Investment, PartnerFinanceService additionally creates a
// matching PartnerWithdrawal for OwedByPartner, since they funded the payoff from the business
// instead of their own pocket.
public class PartnerSettlement : BaseEntity
{
    public int OwedByPartnerId { get; set; }
    public Partner OwedByPartner { get; set; } = null!;

    public int OwedToPartnerId { get; set; }
    public Partner OwedToPartner { get; set; } = null!;

    public decimal Amount { get; set; }
    public DateTime SettledDate { get; set; } = DateTime.UtcNow;
    public string? Note { get; set; }
    public PartnerSettlementSource Source { get; set; } = PartnerSettlementSource.Self;

    /// <summary>Set when this settlement was recorded against one specific expense line (the
    /// "Mark as Paid" button on an expense row) rather than as a generic pair-level payoff (the
    /// "Currently Owed" summary's "Mark as Paid") - lets that one row show as settled without
    /// guessing which of a pair's several expenses a generic payment was for.</summary>
    public int? ExpenseId { get; set; }
    public Expense? Expense { get; set; }
}
