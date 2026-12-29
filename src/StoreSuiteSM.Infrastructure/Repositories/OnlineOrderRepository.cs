using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class OnlineOrderRepository : Repository<OnlineOrder>, IOnlineOrderRepository
{
    public OnlineOrderRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<OnlineOrder?> GetByIdWithItemsAsync(int id) =>
        await DbSet.Include(o => o.Items).ThenInclude(i => i.ProductItem)
            .FirstOrDefaultAsync(o => o.Id == id);

    public async Task<IReadOnlyList<OnlineOrder>> GetAllWithItemsAsync() =>
        await DbSet.Include(o => o.Items).ThenInclude(i => i.ProductItem)
            .AsNoTracking()
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();
}
