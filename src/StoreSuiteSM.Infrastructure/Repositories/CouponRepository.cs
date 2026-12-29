using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class CouponRepository : Repository<Coupon>, ICouponRepository
{
    public CouponRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<Coupon>> GetAllOrderedAsync() =>
        await DbSet.AsNoTracking().OrderByDescending(c => c.CreatedAt).ToListAsync();

    public async Task<Coupon?> GetByCodeAsync(string code) =>
        await DbSet.FirstOrDefaultAsync(c => c.Code == code.Trim().ToUpper());
}
