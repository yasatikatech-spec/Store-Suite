using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class ProductReviewRepository : Repository<ProductReview>, IProductReviewRepository
{
    public ProductReviewRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ProductReview>> GetApprovedForProductAsync(int productItemId) =>
        await DbSet.AsNoTracking()
            .Where(r => r.ProductItemId == productItemId && r.IsApproved)
            .OrderByDescending(r => r.CreatedAt)
            .Include(r => r.ProductItem)
            .ToListAsync();

    public async Task<IReadOnlyList<ProductReview>> GetFeaturedApprovedAsync(int limit) =>
        await DbSet.AsNoTracking()
            .Where(r => r.IsApproved && r.IsFeatured)
            .OrderByDescending(r => r.CreatedAt)
            .Take(limit)
            .Include(r => r.ProductItem)
            .ToListAsync();

    public async Task<(IReadOnlyList<ProductReview> Items, int TotalCount)> GetPagedAsync(string? search, bool? isApproved, int page, int pageSize)
    {
        var query = DbSet.AsNoTracking().AsQueryable();

        if (isApproved.HasValue)
        {
            query = query.Where(r => r.IsApproved == isApproved.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r => EF.Functions.ILike(r.CustomerName, $"%{term}%") || EF.Functions.ILike(r.Comment, $"%{term}%"));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(r => r.ProductItem)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<int> CountPendingAsync() =>
        await DbSet.CountAsync(r => !r.IsApproved);
}
