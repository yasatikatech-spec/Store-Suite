using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class ProductItemRepository : Repository<ProductItem>, IProductItemRepository
{
    public ProductItemRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<ProductItem?> GetByIdWithCategoryAsync(int id) =>
        await DbSet.Include(p => p.Category).Include(p => p.Batches)
            .Include(p => p.ProductType)
            .Include(p => p.AttributeValues).ThenInclude(v => v.ProductTypeAttribute)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<IReadOnlyList<ProductItem>> GetAllWithCategoryAsync(CancellationToken cancellationToken = default) =>
        await DbSet.Include(p => p.Category).Include(p => p.Batches)
            .Include(p => p.ProductType)
            .Include(p => p.AttributeValues).ThenInclude(v => v.ProductTypeAttribute)
            .Include(p => p.Images)
            .AsNoTracking().ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<ProductItem> Items, int TotalCount)> GetPagedWithCategoryAsync(string? search, int? categoryId, bool? isPublishedOnline, string? stockFilter, string? sortBy, string? sortDir, int page, int pageSize)
    {
        var query = DbSet.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(p => EF.Functions.ILike(p.Sku, $"%{term}%") || EF.Functions.ILike(p.Name, $"%{term}%"));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (isPublishedOnline.HasValue)
        {
            query = query.Where(p => p.IsPublishedOnline == isPublishedOnline.Value);
        }

        // Stock is a sum over Batches rather than a stored column, so the threshold comparisons
        // below translate to a correlated subquery - still evaluated in SQL, not in memory.
        query = stockFilter switch
        {
            "out" => query.Where(p => p.Batches.Sum(b => (int?)b.QuantityRemaining) == null || p.Batches.Sum(b => b.QuantityRemaining) <= 0),
            "low" => query.Where(p => p.Batches.Sum(b => b.QuantityRemaining) > 0 && p.Batches.Sum(b => b.QuantityRemaining) <= p.ReorderLevel),
            "instock" => query.Where(p => p.Batches.Sum(b => b.QuantityRemaining) > p.ReorderLevel),
            _ => query
        };

        var totalCount = await query.CountAsync();

        var descending = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        var ordered = sortBy?.ToLowerInvariant() switch
        {
            "name" => descending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
            "type" => descending ? query.OrderByDescending(p => p.ProductType.Name) : query.OrderBy(p => p.ProductType.Name),
            "category" => descending ? query.OrderByDescending(p => p.Category.Name) : query.OrderBy(p => p.Category.Name),
            "stock" => descending ? query.OrderByDescending(p => p.Batches.Sum(b => b.QuantityRemaining)) : query.OrderBy(p => p.Batches.Sum(b => b.QuantityRemaining)),
            _ => descending ? query.OrderByDescending(p => p.Sku) : query.OrderBy(p => p.Sku)
        };

        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(p => p.Category)
            .Include(p => p.Batches)
            .Include(p => p.ProductType)
            .Include(p => p.AttributeValues).ThenInclude(v => v.ProductTypeAttribute)
            .Include(p => p.Images)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<ProductItem>> GetLowStockAsync()
    {
        var items = await DbSet.Include(p => p.Category).Include(p => p.Batches)
            .Include(p => p.ProductType)
            .Include(p => p.AttributeValues).ThenInclude(v => v.ProductTypeAttribute)
            .Include(p => p.Images)
            .AsNoTracking().ToListAsync();
        return items.Where(p => p.Batches.Sum(b => b.QuantityRemaining) <= p.ReorderLevel).ToList();
    }
}
