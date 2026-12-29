using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class StockCorrectionRepository : Repository<StockCorrection>, IStockCorrectionRepository
{
    public StockCorrectionRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<StockCorrection>> GetAllWithDetailsAsync() =>
        await DbSet
            .Include(c => c.ProductBatch).ThenInclude(b => b.ProductItem)
            .AsNoTracking()
            .OrderByDescending(c => c.CorrectionDate)
            .ToListAsync();

    public async Task<IReadOnlyList<StockCorrection>> GetByProductIdAsync(int productItemId) =>
        await DbSet
            .Include(c => c.ProductBatch)
            .AsNoTracking()
            .Where(c => c.ProductBatch.ProductItemId == productItemId)
            .OrderByDescending(c => c.CorrectionDate)
            .ToListAsync();
}
