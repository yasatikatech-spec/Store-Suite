using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface IProductReviewService
{
    /// <summary>Public submission path. Always creates the review as unapproved/unfeatured —
    /// there's no customer login to gate this, so admin approval is the only moderation step.</summary>
    Task<ServiceResult<ProductReviewDto>> SubmitAsync(int productItemId, string customerName, int rating, string comment);

    Task<IReadOnlyList<ProductReviewDto>> GetApprovedForProductAsync(int productItemId);
    Task<IReadOnlyList<ProductReviewDto>> GetFeaturedForHomeAsync(int limit = 6);

    Task<PagedResult<ProductReviewDto>> GetPagedAsync(string? search, bool? isApproved, int page, int pageSize);
    Task<int> GetPendingCountAsync();
    Task<ServiceResult> ApproveAsync(int id);
    Task<ServiceResult> SetFeaturedAsync(int id, bool isFeatured);
    Task<ServiceResult> DeleteAsync(int id);
}
