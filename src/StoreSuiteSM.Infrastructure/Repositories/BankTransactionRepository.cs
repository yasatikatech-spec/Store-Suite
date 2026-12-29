using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class BankTransactionRepository : Repository<BankTransaction>, IBankTransactionRepository
{
    public BankTransactionRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<BankTransaction>> GetOrderedAsync() =>
        await DbSet
            .AsNoTracking()
            .OrderByDescending(b => b.TransactionDate)
            .ThenByDescending(b => b.Id)
            .ToListAsync();
}
