using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class PurchaseOrderRepository : Repository<PurchaseOrder>, IPurchaseOrderRepository
{
    public PurchaseOrderRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<PurchaseOrder?> GetByIdWithItemsAsync(int id) =>
        await DbSet.Include(o => o.Items).ThenInclude(i => i.Batch).ThenInclude(b => b!.SaleItems)
            .Include(o => o.Returns).ThenInclude(r => r.Items)
            .Include(o => o.Items).ThenInclude(i => i.ProductItem).ThenInclude(pi => pi.ProductType)
            .Include(o => o.Items).ThenInclude(i => i.ProductItem).ThenInclude(pi => pi.AttributeValues).ThenInclude(v => v.ProductTypeAttribute)
            .Include(o => o.PartnerShares).ThenInclude(ps => ps.Partner)
            .FirstOrDefaultAsync(o => o.Id == id);

    public async Task<IReadOnlyList<PurchaseOrder>> GetAllWithItemsAsync(CancellationToken cancellationToken = default) =>
        await DbSet.Include(o => o.Items).ThenInclude(i => i.ProductItem).ThenInclude(pi => pi.ProductType)
            .Include(o => o.Items).ThenInclude(i => i.ProductItem).ThenInclude(pi => pi.AttributeValues).ThenInclude(v => v.ProductTypeAttribute)
            .Include(o => o.PartnerShares).ThenInclude(ps => ps.Partner)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<PurchaseOrder> Items, int TotalCount)> GetPagedWithItemsAsync(string? search, int page, int pageSize)
    {
        var query = DbSet.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(o =>
                EF.Functions.ILike(o.OrderNumber, $"%{term}%") ||
                EF.Functions.ILike(o.SupplierName, $"%{term}%") ||
                (o.PurchaseInvoiceNumber != null && EF.Functions.ILike(o.PurchaseInvoiceNumber, $"%{term}%")));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(o => o.OrderDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(o => o.Items).ThenInclude(i => i.ProductItem).ThenInclude(pi => pi.ProductType)
            .Include(o => o.Items).ThenInclude(i => i.ProductItem).ThenInclude(pi => pi.AttributeValues).ThenInclude(v => v.ProductTypeAttribute)
            .Include(o => o.PartnerShares).ThenInclude(ps => ps.Partner)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<IReadOnlyList<PurchaseOrder>> GetByDateRangeAsync(DateTime from, DateTime to) =>
        await DbSet.Include(o => o.Items).ThenInclude(i => i.ProductItem)
            .Include(o => o.PartnerShares).ThenInclude(s => s.Partner)
            .AsNoTracking()
            .Where(o => o.OrderDate >= from && o.OrderDate <= to)
            .ToListAsync();
}
