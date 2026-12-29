using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface ICustomerFeedbackPhotoService
{
    /// <summary>Public submission path - the storefront's photo-booth page. No customer login, so
    /// there's no moderation gate before this; the admin Delete action is the only cleanup step.
    /// customerName is optional; rating is validated 1-5 when provided.</summary>
    Task<ServiceResult<CustomerFeedbackPhotoDto>> SubmitAsync(string imageUrl, string? customerName, int? rating);

    Task<IReadOnlyList<CustomerFeedbackPhotoDto>> GetAllAsync();

    /// <summary>Admin-curated subset for the storefront's Home page marquee - see IsFeatured.</summary>
    Task<IReadOnlyList<CustomerFeedbackPhotoDto>> GetFeaturedAsync(int limit = 12);

    Task<CustomerFeedbackPhotoDto?> GetByIdAsync(int id);
    Task<ServiceResult> SetFeaturedAsync(int id, bool isFeatured);
    Task<ServiceResult> DeleteAsync(int id);
}
