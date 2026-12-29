using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class StockNotificationRequestRepository : Repository<StockNotificationRequest>, IStockNotificationRequestRepository
{
    public StockNotificationRequestRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<StockNotificationRequest>> GetPendingWithProductAsync() =>
        await DbSet.AsNoTracking()
            .Include(r => r.ProductItem)
            .Where(r => !r.IsNotified)
            .OrderBy(r => r.ProductItem.Name)
            .ThenBy(r => r.CreatedAt)
            .ToListAsync();

    public async Task<IReadOnlyList<StockNotificationRequest>> GetPendingForProductAsync(int productItemId) =>
        await DbSet.Where(r => r.ProductItemId == productItemId && !r.IsNotified).ToListAsync();
}
