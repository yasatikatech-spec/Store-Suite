using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.Interfaces;

public interface IPurchaseOrderService
{
    Task<IReadOnlyList<PurchaseOrderDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<PurchaseOrderDto>> GetPagedAsync(string? search, int page, int pageSize);
    Task<PurchaseOrderDto?> GetByIdAsync(int id);
    Task<ServiceResult<PurchaseOrderDto>> CreateAsync(PurchaseOrderDto dto);
    Task<ServiceResult<PurchaseOrderDto>> UpdateAsync(PurchaseOrderDto dto);
    Task<ServiceResult> DeleteAsync(int id);
    Task<ServiceResult> ReceiveAsync(int id, IReadOnlyList<ReceivePurchaseOrderLineItemDto> lineItems);
    Task<ServiceResult> CancelAsync(int id);
    Task<ServiceResult> ReturnAsync(CreatePurchaseReturnDto dto);
    Task<ServiceResult<PurchaseOrderDto>> UpdateSupplierPaymentAsync(
        int purchaseOrderId, SupplierPaymentStatus paymentStatus, DateTime? followUpDate, decimal? balanceAmount, PaymentMethod paymentMethod);
}
