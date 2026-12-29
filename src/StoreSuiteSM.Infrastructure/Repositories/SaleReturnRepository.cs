using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class SaleReturnRepository : Repository<SaleReturn>, ISaleReturnRepository
{
    public SaleReturnRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<SaleReturn>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default) =>
        await DbSet
            .Include(r => r.Sale)
            .Include(r => r.Items).ThenInclude(i => i.SaleItem).ThenInclude(si => si.ProductBatch).ThenInclude(b => b.PurchaseOrderItem).ThenInclude(poi => poi.PurchaseOrder).ThenInclude(po => po.PartnerShares)
            .AsNoTracking()
            .OrderByDescending(r => r.ReturnDate)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SaleReturn>> GetBySaleIdAsync(int saleId) =>
        await DbSet
            .Include(r => r.Items).ThenInclude(i => i.SaleItem).ThenInclude(si => si.ProductBatch).ThenInclude(b => b.ProductItem)
            .AsNoTracking()
            .Where(r => r.SaleId == saleId)
            .OrderByDescending(r => r.ReturnDate)
            .ToListAsync();

    public async Task<IReadOnlyList<SaleReturn>> GetByDateRangeAsync(DateTime from, DateTime to) =>
        await DbSet
            .Include(r => r.Sale)
            .Include(r => r.Items).ThenInclude(i => i.SaleItem).ThenInclude(si => si.ProductBatch).ThenInclude(b => b.ProductItem)
            .AsNoTracking()
            .Where(r => r.ReturnDate >= from && r.ReturnDate <= to)
            .OrderByDescending(r => r.ReturnDate)
            .ToListAsync();
}
