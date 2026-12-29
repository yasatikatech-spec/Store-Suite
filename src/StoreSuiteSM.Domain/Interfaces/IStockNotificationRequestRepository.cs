using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface IStockNotificationRequestRepository : IRepository<StockNotificationRequest>
{
    Task<IReadOnlyList<StockNotificationRequest>> GetPendingWithProductAsync();
    Task<IReadOnlyList<StockNotificationRequest>> GetPendingForProductAsync(int productItemId);
}
