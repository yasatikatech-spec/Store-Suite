using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class ExpenseCategoryRepository : Repository<ExpenseCategory>, IExpenseCategoryRepository
{
    public ExpenseCategoryRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<bool> HasExpensesAsync(int categoryId) =>
        await Context.Set<Expense>().AnyAsync(e => e.CategoryId == categoryId);
}
