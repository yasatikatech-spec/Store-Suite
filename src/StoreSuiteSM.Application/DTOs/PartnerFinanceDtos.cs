using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.DTOs;

public class PartnerFinancialSummaryDto
{
    public int PartnerId { get; set; }
    public string PartnerName { get; set; } = string.Empty;

    /// <summary>Invested in Stock - the current, live value of unsold stock this partner funded
    /// (fresh cash + reinvested profit across every purchase order share), minus whatever's since
    /// been sold (see SaleCostRecovered). Decreases as their stock sells, unlike a simple lifetime
    /// commitment total.</summary>
    public decimal Invested { get; set; }

    /// <summary>Lifetime, unreduced - the sum of the cost portion recovered across every Sale this
    /// partner has ever had a stake in. Does NOT reflect Reinvested/Expense Share/Withdrawn - it's a
    /// historical fact about sales, not a live balance. See AvailableToWithdraw for what's actually
    /// still sitting in Cash in Hand after those draw-downs.</summary>
    public decimal SaleCostRecovered { get; set; }

    /// <summary>This partner's share of total sale revenue (the full amount customers were charged,
    /// before deducting cost) across every sale involving stock they helped fund — not to be
    /// confused with ProfitEarned, which is revenue minus cost.</summary>
    public decimal TotalSaleAmount { get; set; }

    /// <summary>Lifetime, unreduced - the sum of the profit portion recognized across every Sale
    /// this partner has ever had a stake in. Does NOT reflect Reinvested/Expense Share/Withdrawn -
    /// see AvailableToWithdraw for the live, post-draw-down figure.</summary>
    public decimal ProfitEarned { get; set; }

    /// <summary>This partner's proportional cut of ALL store expenses (regardless of who paid them),
    /// split by their share of total profit earned across all partners. There is no reimbursement
    /// credit for whoever physically paid — every partner, including the payer, simply bears their
    /// own share; settling the payer's out-of-pocket cash back is handled outside this tool.</summary>
    public decimal ExpenseShare { get; set; }

    /// <summary>Lifetime, unreduced - the profit-funded portion of every purchase order share this
    /// partner has funded from their own Cash in Hand instead of fresh money (see
    /// PurchaseOrderPartner.NewAmount). Draws down Cash in Hand the same as Expense Share/Withdrawn,
    /// but isn't lost - it's already counted in Invested in Stock instead (see
    /// PartnerFinanceService.ComputeInvestedByPartner), so SaleCostRecovered + ProfitEarned -
    /// ExpenseShare = WithdrawnDirect + Reinvested + AvailableToWithdraw.</summary>
    public decimal Reinvested { get; set; }

    /// <summary>Every PartnerWithdrawal for this partner, regardless of source - see
    /// WithdrawnSettlement/WithdrawnDirect for the breakdown.</summary>
    public decimal Withdrawn { get; set; }

    /// <summary>The portion of Withdrawn that was auto-created by settling a debt to another
    /// partner (PartnerWithdrawalSource.SettlementPayout) - this partner never personally pocketed
    /// this cash, it went straight to paying off what they owed. Doesn't reduce AvailableToWithdraw
    /// a second time - it's the cash realization of an obligation ExpenseShare already deducted. See
    /// WithdrawnDirect for the rest.</summary>
    public decimal WithdrawnSettlement { get; set; }

    /// <summary>Lifetime total received from other partners settling what they owed this partner
    /// (PartnerSettlementSource.Investment only - a Self-funded settlement never touches business
    /// money). Purely informational, like WithdrawnSettlement on the payer's side: this partner
    /// already fronted that money personally when the expense was paid, so being paid back is a
    /// wash, not new equity - it does NOT increase Balance/AvailableToWithdraw.</summary>
    public decimal SettlementReceived { get; set; }

    /// <summary>Derived: real cash this partner took out for themselves - Withdrawn minus the
    /// settlement-payout portion.</summary>
    public decimal WithdrawnDirect => Withdrawn - WithdrawnSettlement;

    /// <summary>This partner's total stake in the business: Invested in Stock + Cash in Hand
    /// (SaleCostRecovered + ProfitEarned). Not the same as liquid cash on hand — a chunk of
    /// Invested is stock, not cash. Delivery charge is not included: it's money collected from the
    /// customer to cover shipping, not business profit, so it never flows into partner equity.</summary>
    public decimal Balance { get; set; }

    /// <summary>Derived, not stored: SaleCostRecovered + ProfitEarned - both are already net of
    /// Withdrawn (see ApplyCashInHandSpillover), so this is the actual ceiling on a new withdrawal
    /// or reinvestment right now. This exact value is what RecordWithdrawalAsync and
    /// ValidatePartnerSharesAsync (PurchaseOrderService) enforce as the hard cap - same code path,
    /// not a separately maintained number, so it can't drift out of sync with the enforced limit.</summary>
    public decimal AvailableToWithdraw { get; set; }
}

public class PartnerLedgerEntryDto
{
    // Only set when this entry appears in the combined all-partners ledger - a single partner's
    // own ledger (Partners > [partner] > Details) already knows whose entries it's showing.
    public int PartnerId { get; set; }
    public string PartnerName { get; set; } = string.Empty;

    public DateTime Date { get; set; }

    /// <summary>When the underlying record was actually created (BaseEntity.CreatedAt) - used only
    /// as a tie-breaker when sorting entries that share the same Date. Date fields entered via a
    /// plain HTML date picker (Purchase Order date, Withdrawal date, Expense date, ...) carry no
    /// time component and default to midnight, so two same-day entries can otherwise sort in an
    /// order that doesn't match when they were actually recorded.</summary>
    public DateTime CreatedAt { get; set; }

    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>Free-text note, if any - only ever set for a Withdrawal (its optional Note).
    /// Everything else leaves this blank; Description already carries the full explanation.</summary>
    public string? Remarks { get; set; }

    /// <summary>Signed: positive for money in (investment, sale, profit), negative for money out
    /// (expense share, withdrawal). For a "Sale" entry, this is the FULL cash in (cost recovered +
    /// profit combined) - see CostRecoveredAmount for the cost portion of it.</summary>
    public decimal Amount { get; set; }

    /// <summary>Only set (non-zero) for Type == "Sale" - the cost-basis portion of Amount that
    /// flows back out of Invested in Stock and into Cash in Hand's Sale Cost bucket. The remainder
    /// (Amount - CostRecoveredAmount) is profit.</summary>
    public decimal CostRecoveredAmount { get; set; }

    /// <summary>How this entry moved - "Cash"/"Bank Transfer"/"UPI"/etc. for a real payment
    /// (Investment, Expense Share, Withdrawal), or "Journal" for a computed/notional entry with no
    /// distinct payment event (Reinvested, Sale).</summary>
    public string PaymentMethod { get; set; } = string.Empty;

    /// <summary>True for an entry shown purely for transparency, with no real Debit/Credit and no
    /// effect on the running balance. Nothing currently sets this.</summary>
    public bool IsInformational { get; set; }

    /// <summary>Only set for Type == "Withdrawal" — the PartnerWithdrawal.Id, so it can be deleted/corrected.</summary>
    public int? WithdrawalId { get; set; }
}

public class MonthlyPointDto
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
}

public class PartnerFinancialDetailDto
{
    public int PartnerId { get; set; }
    public string PartnerName { get; set; } = string.Empty;
    public decimal Invested { get; set; }
    public decimal SaleCostRecovered { get; set; }
    public decimal TotalSaleAmount { get; set; }
    public decimal ProfitEarned { get; set; }
    public decimal ExpenseShare { get; set; }

    /// <summary>See PartnerFinancialSummaryDto.Reinvested for what this means.</summary>
    public decimal Reinvested { get; set; }

    /// <summary>See PartnerFinancialSummaryDto.Withdrawn/WithdrawnSettlement/WithdrawnDirect.</summary>
    public decimal Withdrawn { get; set; }
    public decimal WithdrawnSettlement { get; set; }
    public decimal WithdrawnDirect => Withdrawn - WithdrawnSettlement;

    /// <summary>See PartnerFinancialSummaryDto.SettlementReceived.</summary>
    public decimal SettlementReceived { get; set; }

    public decimal Balance { get; set; }

    /// <summary>Derived: current Sale Cost + Profit still in Cash in Hand, after Reinvested/Expense
    /// Share/Withdrawn - see PartnerFinancialSummaryDto.AvailableToWithdraw.</summary>
    public decimal AvailableToWithdraw { get; set; }

    public List<PartnerLedgerEntryDto> Ledger { get; set; } = new();
    public List<MonthlyPointDto> ProfitTrend { get; set; } = new();
}

public class CreatePartnerWithdrawalDto
{
    public int PartnerId { get; set; }
    public decimal Amount { get; set; }
    public DateTime WithdrawalDate { get; set; } = DateTime.UtcNow;
    public string? Note { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
}

/// <summary>How much one partner still owes another from expenses that partner paid personally —
/// their share, netted against any settlement payments already recorded. Purely informational: it
/// never affects Invested/Profit/Withdrawn/Balance, since it's a personal debt between people, not
/// a change in business ownership equity.</summary>
public class PartnerSettlementDto
{
    public int OwedByPartnerId { get; set; }
    public string OwedByPartnerName { get; set; } = string.Empty;
    public int OwedToPartnerId { get; set; }
    public string OwedToPartnerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

/// <summary>One expense someone paid for personally, with each other partner's computed share and
/// their current overall standing with the payer - the "I paid this, here's who owes what" view
/// that a plain ower-centric Settlements list can't show, since the payer's own role in the
/// transaction otherwise never appears anywhere.</summary>
public class ExpensePaidByPartnerDto
{
    public int ExpenseId { get; set; }
    public string Description { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public DateTime ExpenseDate { get; set; }
    public decimal Amount { get; set; }
    public int PaidByPartnerId { get; set; }
    public string PaidByPartnerName { get; set; } = string.Empty;

    /// <summary>The payer's own fair share of this expense - permanent, not owed by/to anyone.</summary>
    public decimal PayerOwnShare { get; set; }

    public List<ExpenseOwerShareDto> OwerShares { get; set; } = new();
}

public class ExpenseOwerShareDto
{
    public int PartnerId { get; set; }
    public string PartnerName { get; set; } = string.Empty;

    /// <summary>This partner's share of THIS specific expense.</summary>
    public decimal ShareAmount { get; set; }

    /// <summary>True when a settlement recorded via this expense's own "Mark as Paid" exists for
    /// this partner - see PartnerSettlement.ExpenseId. A generic pair-level settlement (from
    /// "Currently Owed") never sets this, since it isn't known which expense it covers.</summary>
    public bool IsSettled { get; set; }
}

public class PartnerSettlementHistoryDto
{
    public int Id { get; set; }
    public string OwedByPartnerName { get; set; } = string.Empty;
    public string OwedToPartnerName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime SettledDate { get; set; }
    public string? Note { get; set; }
    public PartnerSettlementSource Source { get; set; }
}

public class RecordPartnerSettlementDto
{
    public int OwedByPartnerId { get; set; }
    public int OwedToPartnerId { get; set; }
    public decimal Amount { get; set; }
    public DateTime SettledDate { get; set; } = DateTime.UtcNow;
    public string? Note { get; set; }

    /// <summary>Set only when settling one specific expense line - see PartnerSettlement.ExpenseId.</summary>
    public int? ExpenseId { get; set; }

    /// <summary>Self: paid with the ower's own personal cash, no balance impact.
    /// Investment: ower withdrew the amount from the business to fund the payoff — this creates a
    /// matching PartnerWithdrawal for them, same as recording a withdrawal directly.</summary>
    public PartnerSettlementSource Source { get; set; } = PartnerSettlementSource.Self;
}

public class YasatikaWalletDto
{
    public decimal Balance { get; set; }
    public decimal TotalSaleCashIn { get; set; }
    public decimal TotalReinvested { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal TotalWithdrawn { get; set; }
    public List<WalletPartnerBalanceDto> PartnerBalances { get; set; } = new();
    public List<PartnerLedgerEntryDto> Transactions { get; set; } = new();
}

public class WalletPartnerBalanceDto
{
    public int PartnerId { get; set; }
    public string PartnerName { get; set; } = string.Empty;
    public decimal AvailableBalance { get; set; }
}
