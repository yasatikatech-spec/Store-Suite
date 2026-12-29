using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface IExpenseCategoryRepository : IRepository<ExpenseCategory>
{
    Task<bool> HasExpensesAsync(int categoryId);
}
