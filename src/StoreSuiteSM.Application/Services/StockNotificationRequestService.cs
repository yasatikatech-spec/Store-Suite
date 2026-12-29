using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class StockNotificationRequestService : IStockNotificationRequestService
{
    private readonly IUnitOfWork _unitOfWork;

    public StockNotificationRequestService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult> RequestAsync(int productItemId, string contactValue)
    {
        contactValue = contactValue?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(contactValue) || contactValue.Length > 30)
        {
            return ServiceResult.Failure("Please enter a valid WhatsApp number.");
        }

        var product = await _unitOfWork.ProductItems.GetByIdAsync(productItemId);
        if (product is null)
        {
            return ServiceResult.Failure("Product not found.");
        }

        var alreadyPending = await _unitOfWork.StockNotificationRequests.GetPendingForProductAsync(productItemId);
        if (alreadyPending.Any(r => r.ContactValue == contactValue))
        {
            return ServiceResult.Success();
        }

        await _unitOfWork.StockNotificationRequests.AddAsync(new StockNotificationRequest
        {
            ProductItemId = productItemId,
            ContactValue = contactValue
        });
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<IReadOnlyList<StockNotificationRequestDto>> GetPendingAsync()
    {
        var requests = await _unitOfWork.StockNotificationRequests.GetPendingWithProductAsync();
        return requests.Select(r => new StockNotificationRequestDto
        {
            Id = r.Id,
            ProductItemId = r.ProductItemId,
            ProductName = r.ProductItem.Name,
            ContactValue = r.ContactValue,
            CreatedAt = r.CreatedAt
        }).ToList();
    }

    public async Task<ServiceResult> MarkProductNotifiedAsync(int productItemId)
    {
        var pending = await _unitOfWork.StockNotificationRequests.GetPendingForProductAsync(productItemId);
        if (pending.Count == 0)
        {
            return ServiceResult.Failure("No pending requests for this product.");
        }

        foreach (var request in pending)
        {
            request.IsNotified = true;
            request.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.StockNotificationRequests.Update(request);
        }

        await _unitOfWork.SaveChangesAsync();
        return ServiceResult.Success();
    }
}
