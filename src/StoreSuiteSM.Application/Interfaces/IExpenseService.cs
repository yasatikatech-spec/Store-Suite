using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface IExpenseService
{
    Task<IReadOnlyList<ExpenseDto>> GetAllAsync();
    Task<ExpenseDto?> GetByIdAsync(int id);
    Task<ExpenseSummaryDto> GetSummaryAsync(DateTime fromDate, DateTime toDate);
    Task<ServiceResult<ExpenseDto>> CreateAsync(CreateExpenseDto dto);
    Task<ServiceResult<ExpenseDto>> UpdateAsync(UpdateExpenseDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
