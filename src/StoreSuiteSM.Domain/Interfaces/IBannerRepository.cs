using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface IBannerRepository : IRepository<Banner>
{
    Task<IReadOnlyList<Banner>> GetAllOrderedAsync();
    Task<IReadOnlyList<Banner>> GetActiveOrderedAsync();
}
