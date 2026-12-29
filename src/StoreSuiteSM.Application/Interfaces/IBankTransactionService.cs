using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.Interfaces;

public interface IBankTransactionService
{
    Task<BankTransactionSummaryDto> GetSummaryAsync(DateTime? fromDate = null, DateTime? toDate = null, BankTransactionType? type = null);
    Task<BankTransactionDto?> GetByIdAsync(int id);
    Task<ServiceResult<BankTransactionDto>> CreateAsync(CreateBankTransactionDto dto);
    Task<ServiceResult<BankTransactionDto>> UpdateAsync(UpdateBankTransactionDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
