using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface ISaleRepository : IRepository<Sale>
{
    Task<Sale?> GetByIdWithItemsAsync(int id);
    Task<IReadOnlyList<Sale>> GetAllWithItemsAsync(CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Sale> Items, int TotalCount)> GetPagedWithItemsAsync(string? search, int page, int pageSize);
    Task<IReadOnlyList<Sale>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
}
