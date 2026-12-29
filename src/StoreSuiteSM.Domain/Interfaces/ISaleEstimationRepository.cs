using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface ISaleEstimationRepository : IRepository<SaleEstimation>
{
    Task<SaleEstimation?> GetByIdWithItemsAsync(int id);
    Task<IReadOnlyList<SaleEstimation>> GetAllWithItemsAsync();
    Task<(IReadOnlyList<SaleEstimation> Items, int TotalCount)> GetPagedWithItemsAsync(string? search, int page, int pageSize);
}
