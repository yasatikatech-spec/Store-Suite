using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class SaleRepository : Repository<Sale>, ISaleRepository
{
    public SaleRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<Sale?> GetByIdWithItemsAsync(int id) =>
        await DbSet.Include(s => s.Items).ThenInclude(i => i.ProductBatch).ThenInclude(b => b.ProductItem).ThenInclude(pi => pi.ProductType)
            .Include(s => s.Items).ThenInclude(i => i.ProductBatch).ThenInclude(b => b.ProductItem).ThenInclude(pi => pi.AttributeValues).ThenInclude(v => v.ProductTypeAttribute)
            .Include(s => s.Items).ThenInclude(i => i.ProductBatch).ThenInclude(b => b.PurchaseOrderItem).ThenInclude(poi => poi.PurchaseOrder).ThenInclude(po => po.PartnerShares).ThenInclude(ps => ps.Partner)
            .Include(s => s.Items).ThenInclude(i => i.ReturnItems)
            .Include(s => s.Expenses).ThenInclude(e => e.Category)
            .FirstOrDefaultAsync(s => s.Id == id);

    public async Task<IReadOnlyList<Sale>> GetAllWithItemsAsync(CancellationToken cancellationToken = default) =>
        await DbSet.Include(s => s.Items).ThenInclude(i => i.ProductBatch).ThenInclude(b => b.ProductItem).ThenInclude(p => p.Category)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<Sale> Items, int TotalCount)> GetPagedWithItemsAsync(string? search, int page, int pageSize)
    {
        var query = DbSet.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s => EF.Functions.ILike(s.InvoiceNumber, $"%{term}%") || EF.Functions.ILike(s.CustomerName, $"%{term}%"));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(s => s.SaleDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(s => s.Items).ThenInclude(i => i.ProductBatch).ThenInclude(b => b.ProductItem)
            .Include(s => s.Expenses)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<Sale>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default) =>
        await DbSet.Include(s => s.Items).ThenInclude(i => i.ProductBatch).ThenInclude(b => b.ProductItem)
            .Include(s => s.Items).ThenInclude(i => i.ProductBatch).ThenInclude(b => b.PurchaseOrderItem).ThenInclude(poi => poi.PurchaseOrder).ThenInclude(po => po.PartnerShares).ThenInclude(ps => ps.Partner)
            .Include(s => s.Expenses)
            .AsNoTracking()
            .Where(s => s.SaleDate >= from && s.SaleDate <= to)
            .ToListAsync(cancellationToken);
}
