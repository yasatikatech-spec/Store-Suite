using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class CategoryRepository : Repository<Domain.Entities.Category>, ICategoryRepository
{
    public CategoryRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<bool> HasActiveProductsAsync(int categoryId) =>
        await Context.ProductItems.AnyAsync(p => p.CategoryId == categoryId && p.IsActive);

    public async Task<Domain.Entities.Category?> GetByIdWithProductTypeAsync(int id) =>
        await DbSet.Include(c => c.ProductType).Include(c => c.ParentCategory).Include(c => c.Subcategories)
            .FirstOrDefaultAsync(c => c.Id == id);

    public async Task<IReadOnlyList<Domain.Entities.Category>> GetAllWithProductTypeAsync(CancellationToken cancellationToken = default) =>
        await DbSet.Include(c => c.ProductType).Include(c => c.ParentCategory).Include(c => c.Subcategories)
            .AsNoTracking().ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<Domain.Entities.Category> Items, int TotalCount)> GetPagedWithProductTypeAsync(string? search, int page, int pageSize)
    {
        var query = DbSet.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c => EF.Functions.ILike(c.Name, $"%{term}%"));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(c => c.ProductType)
            .Include(c => c.ParentCategory)
            .Include(c => c.Subcategories)
            .ToListAsync();

        return (items, totalCount);
    }
}
