using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface IExpenseCategoryService
{
    Task<IReadOnlyList<ExpenseCategoryDto>> GetAllAsync();

    /// <summary>Creates a new category, or returns the existing one if a category with the same
    /// name (case-insensitive) already exists — used by the inline "add new category" flow on the
    /// Expense form, so a slightly-mistimed duplicate submission never errors out.</summary>
    Task<ServiceResult<ExpenseCategoryDto>> GetOrCreateAsync(CreateExpenseCategoryDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
