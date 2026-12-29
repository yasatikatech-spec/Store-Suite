using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class CustomerFeedbackPhotoRepository : Repository<CustomerFeedbackPhoto>, ICustomerFeedbackPhotoRepository
{
    public CustomerFeedbackPhotoRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<CustomerFeedbackPhoto>> GetAllNewestFirstAsync() =>
        await DbSet.AsNoTracking().OrderByDescending(p => p.CreatedAt).ToListAsync();

    public async Task<IReadOnlyList<CustomerFeedbackPhoto>> GetFeaturedAsync(int limit) =>
        await DbSet.AsNoTracking()
            .Where(p => p.IsFeatured)
            .OrderByDescending(p => p.CreatedAt)
            .Take(limit)
            .ToListAsync();
}
