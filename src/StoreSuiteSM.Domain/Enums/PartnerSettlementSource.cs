namespace StoreSuiteSM.Domain.Enums;

public enum PartnerSettlementSource
{
    // Paid with the payer's own personal cash — no effect on any business balance.
    Self = 0,

    // Paid by the ower withdrawing their own share from the business to cover it — creates a
    // matching PartnerWithdrawal for the ower, reducing their balance like any other withdrawal.
    Investment = 1
}
