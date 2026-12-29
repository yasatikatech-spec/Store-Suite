using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class BannerRepository : Repository<Banner>, IBannerRepository
{
    public BannerRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Banner>> GetAllOrderedAsync() =>
        await DbSet.AsNoTracking().OrderBy(b => b.DisplayOrder).ThenBy(b => b.Id).ToListAsync();

    public async Task<IReadOnlyList<Banner>> GetActiveOrderedAsync() =>
        await DbSet.AsNoTracking().Where(b => b.IsActive).OrderBy(b => b.DisplayOrder).ThenBy(b => b.Id).ToListAsync();
}
