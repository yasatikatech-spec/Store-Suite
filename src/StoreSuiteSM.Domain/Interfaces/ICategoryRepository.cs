using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface ICategoryRepository : IRepository<Category>
{
    Task<bool> HasActiveProductsAsync(int categoryId);
    Task<Category?> GetByIdWithProductTypeAsync(int id);
    Task<IReadOnlyList<Category>> GetAllWithProductTypeAsync(CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Category> Items, int TotalCount)> GetPagedWithProductTypeAsync(string? search, int page, int pageSize);
}
