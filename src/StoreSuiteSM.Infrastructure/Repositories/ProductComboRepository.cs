using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class ProductComboRepository : Repository<ProductCombo>, IProductComboRepository
{
    public ProductComboRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<ProductCombo>> GetAllOrderedAsync() =>
        await DbSet
            .Include(c => c.Items).ThenInclude(i => i.ProductItem).ThenInclude(pi => pi.Images)
            .Include(c => c.Items).ThenInclude(i => i.Alternatives).ThenInclude(a => a.ProductItem).ThenInclude(pi => pi.Images)
            .AsNoTracking()
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Id)
            .ToListAsync();

    public async Task<IReadOnlyList<ProductCombo>> GetActiveOrderedAsync() =>
        await DbSet
            .Include(c => c.Items).ThenInclude(i => i.ProductItem).ThenInclude(pi => pi.Images)
            .Include(c => c.Items).ThenInclude(i => i.Alternatives).ThenInclude(a => a.ProductItem).ThenInclude(pi => pi.Images)
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Id)
            .ToListAsync();

    public async Task<ProductCombo?> GetByIdWithItemsAsync(int id) =>
        await DbSet
            .Include(c => c.Items).ThenInclude(i => i.ProductItem).ThenInclude(pi => pi.Images)
            .Include(c => c.Items).ThenInclude(i => i.Alternatives).ThenInclude(a => a.ProductItem).ThenInclude(pi => pi.Images)
            .FirstOrDefaultAsync(c => c.Id == id);
}
