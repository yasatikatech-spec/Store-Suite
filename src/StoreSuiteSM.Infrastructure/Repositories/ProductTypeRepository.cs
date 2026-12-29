using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class ProductTypeRepository : Repository<ProductType>, IProductTypeRepository
{
    public ProductTypeRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<ProductType?> GetByIdWithAttributesAsync(int id) =>
        await DbSet.Include(t => t.Attributes.OrderBy(a => a.DisplayOrder))
            .FirstOrDefaultAsync(t => t.Id == id);

    public async Task<IReadOnlyList<ProductType>> GetAllWithAttributesAsync() =>
        await DbSet.Include(t => t.Attributes.OrderBy(a => a.DisplayOrder))
            .AsNoTracking()
            .ToListAsync();

    public async Task<bool> IsInUseAsync(int productTypeId) =>
        await Context.Categories.AnyAsync(c => c.ProductTypeId == productTypeId) ||
        await Context.ProductItems.AnyAsync(p => p.ProductTypeId == productTypeId);
}
