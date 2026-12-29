using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.Interfaces;

public interface IOnlineOrderService
{
    Task<IReadOnlyList<OnlineOrderDto>> GetAllAsync();
    Task<OnlineOrderDto?> GetByIdAsync(int id);
    Task<ServiceResult<OnlineOrderDto>> PlaceOrderAsync(PlaceOnlineOrderDto dto);
    Task<ServiceResult<OnlineOrderDto>> UpdateStatusAsync(int id, OnlineOrderStatus status);
}
