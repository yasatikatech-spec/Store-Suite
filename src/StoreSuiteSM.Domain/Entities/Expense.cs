using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Domain.Entities;

public class Expense : BaseEntity
{
    public int CategoryId { get; set; }
    public ExpenseCategory Category { get; set; } = null!;

    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    // Set when a partner fronted this cost personally — informational only (see
    // PartnerFinanceService.GetOwedSettlementsAsync for how this feeds the Settlements page).
    public int? PaidByPartnerId { get; set; }
    public Partner? PaidByPartner { get; set; }

    // True once every other partner's share of this expense has been settled with PaidByPartner,
    // via PartnerFinanceService.MarkExpenseAsFullySettledAsync - a single explicit flag rather than
    // deriving "settled" from the pairwise running balance, since that balance can span multiple
    // expenses between the same two partners and wouldn't say whether THIS one specifically is
    // closed. Purely a display marker; doesn't affect any financial calculation.
    public bool IsSettled { get; set; }

    // Set when this expense (e.g. delivery/packaging) belongs to one specific sale rather than
    // the business generally — reduces that sale's own profit figure, see ReportService.
    public int? SaleId { get; set; }
    public Sale? Sale { get; set; }
}
