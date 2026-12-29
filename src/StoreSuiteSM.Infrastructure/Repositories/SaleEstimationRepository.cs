using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Repositories;

public class SaleEstimationRepository : Repository<SaleEstimation>, ISaleEstimationRepository
{
    public SaleEstimationRepository(ApplicationDbContext context) : base(context)
    {
    }

    public async Task<SaleEstimation?> GetByIdWithItemsAsync(int id) =>
        await DbSet
            .Include(s => s.Items).ThenInclude(i => i.ProductBatch).ThenInclude(b => b.ProductItem).ThenInclude(pi => pi.ProductType)
            .Include(s => s.Items).ThenInclude(i => i.ProductBatch).ThenInclude(b => b.ProductItem).ThenInclude(pi => pi.AttributeValues).ThenInclude(v => v.ProductTypeAttribute)
            .Include(s => s.ConvertedSale)
            .FirstOrDefaultAsync(s => s.Id == id);

    public async Task<IReadOnlyList<SaleEstimation>> GetAllWithItemsAsync() =>
        await DbSet.Include(s => s.Items).ThenInclude(i => i.ProductBatch).ThenInclude(b => b.ProductItem)
            .Include(s => s.ConvertedSale)
            .AsNoTracking()
            .ToListAsync();

    public async Task<(IReadOnlyList<SaleEstimation> Items, int TotalCount)> GetPagedWithItemsAsync(string? search, int page, int pageSize)
    {
        var query = DbSet.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s => EF.Functions.ILike(s.EstimateNumber, $"%{term}%") || EF.Functions.ILike(s.CustomerName, $"%{term}%"));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(s => s.EstimateDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(s => s.Items).ThenInclude(i => i.ProductBatch).ThenInclude(b => b.ProductItem)
            .Include(s => s.ConvertedSale)
            .ToListAsync();

        return (items, totalCount);
    }
}
