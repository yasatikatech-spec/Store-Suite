using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Domain.Entities;

public class PartnerWithdrawal : BaseEntity
{
    public int PartnerId { get; set; }
    public Partner Partner { get; set; } = null!;

    public decimal Amount { get; set; }
    public DateTime WithdrawalDate { get; set; } = DateTime.UtcNow;
    public string? Note { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    // Direct (real cash out) vs SettlementPayout (auto-created to fund a debt settlement) - see
    // PartnerWithdrawalSource. Distinguishes the two in the UI so "Withdrawn" isn't a blended
    // number a partner can't audit.
    public PartnerWithdrawalSource Source { get; set; } = PartnerWithdrawalSource.Direct;
}
