using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface ICustomerFeedbackPhotoRepository : IRepository<CustomerFeedbackPhoto>
{
    Task<IReadOnlyList<CustomerFeedbackPhoto>> GetAllNewestFirstAsync();
    Task<IReadOnlyList<CustomerFeedbackPhoto>> GetFeaturedAsync(int limit);
}
