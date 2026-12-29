using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface IProductReviewRepository : IRepository<ProductReview>
{
    Task<IReadOnlyList<ProductReview>> GetApprovedForProductAsync(int productItemId);
    Task<IReadOnlyList<ProductReview>> GetFeaturedApprovedAsync(int limit);
    Task<(IReadOnlyList<ProductReview> Items, int TotalCount)> GetPagedAsync(string? search, bool? isApproved, int page, int pageSize);
    Task<int> CountPendingAsync();
}
