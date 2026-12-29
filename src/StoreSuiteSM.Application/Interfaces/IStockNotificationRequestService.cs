using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface IStockNotificationRequestService
{
    /// <summary>Public submission path from an out-of-stock product page.</summary>
    Task<ServiceResult> RequestAsync(int productItemId, string contactValue);

    /// <summary>Every not-yet-notified request, for the admin Stock Alerts page.</summary>
    Task<IReadOnlyList<StockNotificationRequestDto>> GetPendingAsync();

    /// <summary>Marks every pending request for one product as notified - the single action an
    /// admin takes after restocking it and reaching out to everyone waiting.</summary>
    Task<ServiceResult> MarkProductNotifiedAsync(int productItemId);
}
