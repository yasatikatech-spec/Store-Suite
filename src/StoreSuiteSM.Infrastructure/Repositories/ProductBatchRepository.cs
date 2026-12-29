using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class ProductBatchRepository : Repository<ProductBatch>, IProductBatchRepository
{
    public ProductBatchRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<ProductBatch?> GetByIdWithProductAsync(int id) =>
        await DbSet.Include(b => b.ProductItem).ThenInclude(p => p.ProductType).FirstOrDefaultAsync(b => b.Id == id);

    public async Task<IReadOnlyList<ProductBatch>> GetByProductIdAsync(int productItemId) =>
        await DbSet.Include(b => b.ProductItem).ThenInclude(p => p.ProductType)
            .AsNoTracking()
            .Where(b => b.ProductItemId == productItemId)
            .OrderByDescending(b => b.PurchaseDate)
            .ToListAsync();

    public async Task<IReadOnlyList<ProductBatch>> GetByProductIdWithPurchaseOrderAsync(int productItemId) =>
        await DbSet.Include(b => b.PurchaseOrderItem).ThenInclude(poi => poi.PurchaseOrder)
            .ThenInclude(o => o.Returns).ThenInclude(r => r.Items)
            .AsNoTracking()
            .Where(b => b.ProductItemId == productItemId)
            .OrderBy(b => b.PurchaseDate)
            .ToListAsync();

    public async Task<IReadOnlyList<ProductBatch>> GetSellableBatchesAsync() =>
        await DbSet.Include(b => b.ProductItem).ThenInclude(p => p.ProductType)
            .Include(b => b.ProductItem).ThenInclude(p => p.Images)
            .AsNoTracking()
            .Where(b => b.QuantityRemaining > 0)
            .OrderBy(b => b.ProductItem.Name)
            .ThenBy(b => b.PurchaseDate)
            .ToListAsync();

    // Same as GetSellableBatchesAsync but without the QuantityRemaining > 0 filter - for pickers
    // (like Sale Estimations) that need to reference a batch without requiring it be in stock
    // right now, since quoting a price doesn't reserve or require any actual inventory.
    public async Task<IReadOnlyList<ProductBatch>> GetAllBatchesAsync() =>
        await DbSet.Include(b => b.ProductItem).ThenInclude(p => p.ProductType)
            .Include(b => b.ProductItem).ThenInclude(p => p.Images)
            .AsNoTracking()
            .OrderBy(b => b.ProductItem.Name)
            .ThenBy(b => b.PurchaseDate)
            .ToListAsync();
}
