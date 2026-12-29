namespace StoreSuiteSM.Domain.Enums;

public enum PartnerWithdrawalSource
{
    // Recorded directly via Record Withdrawal — real cash the partner took out for themselves.
    Direct = 0,

    // Auto-created by RecordSettlementAsync when a partner settles what they owe someone else by
    // funding it from the business (PartnerSettlementSource.Investment) — the money never reached
    // the withdrawing partner personally, it went straight to paying off their debt.
    SettlementPayout = 1
}
