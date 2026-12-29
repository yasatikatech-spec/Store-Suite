using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class ExpenseRepository : Repository<Expense>, IExpenseRepository
{
    public ExpenseRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Expense>> GetAllWithPartnerAsync(CancellationToken cancellationToken = default) =>
        await DbSet.Include(e => e.PaidByPartner)
            .Include(e => e.Category)
            .Include(e => e.Sale)
            .AsNoTracking()
            .OrderByDescending(e => e.ExpenseDate)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Expense>> GetByDateRangeAsync(DateTime from, DateTime to) =>
        await DbSet.Include(e => e.PaidByPartner)
            .Include(e => e.Category)
            .AsNoTracking()
            .Where(e => e.ExpenseDate >= from && e.ExpenseDate <= to)
            .OrderByDescending(e => e.ExpenseDate)
            .ToListAsync();
}
