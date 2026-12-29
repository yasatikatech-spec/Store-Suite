using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface IOnlineOrderRepository : IRepository<OnlineOrder>
{
    Task<OnlineOrder?> GetByIdWithItemsAsync(int id);
    Task<IReadOnlyList<OnlineOrder>> GetAllWithItemsAsync();
}
