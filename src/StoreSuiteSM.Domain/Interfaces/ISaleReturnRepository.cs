using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface ISaleReturnRepository : IRepository<SaleReturn>
{
    /// <summary>Every return, deep-included down to partner shares - the same include depth
    /// PartnerFinanceService already needs for Sale.Items, so it can compute cost/profit reversal
    /// per partner without extra queries.</summary>
    Task<IReadOnlyList<SaleReturn>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SaleReturn>> GetBySaleIdAsync(int saleId);

    /// <summary>Every return/exchange in a date range (by ReturnDate), with product/customer
    /// detail loaded for the Returns & Exchanges report.</summary>
    Task<IReadOnlyList<SaleReturn>> GetByDateRangeAsync(DateTime from, DateTime to);
}
