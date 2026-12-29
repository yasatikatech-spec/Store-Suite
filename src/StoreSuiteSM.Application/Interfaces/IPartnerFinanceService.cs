using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface IPartnerFinanceService
{
    Task<IReadOnlyList<PartnerFinancialSummaryDto>> GetAllSummariesAsync(CancellationToken cancellationToken = default);
    Task<PartnerFinancialDetailDto?> GetDetailAsync(int partnerId);

    /// <summary>Every partner's ledger entries combined into one chronological list, each tagged
    /// with PartnerId/PartnerName — for a single all-transactions view instead of clicking into
    /// each partner separately.</summary>
    Task<IReadOnlyList<PartnerLedgerEntryDto>> GetAllLedgerEntriesAsync();
    Task<ServiceResult> RecordWithdrawalAsync(CreatePartnerWithdrawalDto dto);
    Task<ServiceResult> DeleteWithdrawalAsync(int id);

    /// <summary>A partner's current Sale Cost Recovered + Profit (Cash in Hand) - the ceiling for
    /// how much they can withdraw, or draw on when reinvesting into a new purchase order.</summary>
    Task<decimal> GetAvailableCashInHandAsync(int partnerId);

    /// <summary>Net amount each partner still owes another from personally-paid expenses, after
    /// netting any recorded settlement payments. Only pairs with a remaining balance are returned.</summary>
    Task<IReadOnlyList<PartnerSettlementDto>> GetOwedSettlementsAsync();
    Task<IReadOnlyList<PartnerSettlementHistoryDto>> GetSettlementHistoryAsync();
    Task<IReadOnlyList<ExpensePaidByPartnerDto>> GetExpensesPaidByPartnersAsync();
    Task<ServiceResult> RecordSettlementAsync(RecordPartnerSettlementDto dto);
    Task<ServiceResult> DeleteSettlementAsync(int id);
    Task<YasatikaWalletDto> GetWalletAsync();
}
