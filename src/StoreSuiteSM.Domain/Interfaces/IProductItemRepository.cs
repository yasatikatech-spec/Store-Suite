using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface IProductItemRepository : IRepository<ProductItem>
{
    Task<ProductItem?> GetByIdWithCategoryAsync(int id);
    Task<IReadOnlyList<ProductItem>> GetAllWithCategoryAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProductItem>> GetLowStockAsync();
    Task<(IReadOnlyList<ProductItem> Items, int TotalCount)> GetPagedWithCategoryAsync(string? search, int? categoryId, bool? isPublishedOnline, string? stockFilter, string? sortBy, string? sortDir, int page, int pageSize);
}
