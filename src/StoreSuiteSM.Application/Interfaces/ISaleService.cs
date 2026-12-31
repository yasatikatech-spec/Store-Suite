using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.Interfaces;

public interface ISaleService
{
    Task<IReadOnlyList<SaleDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PagedResult<SaleDto>> GetPagedAsync(string? search, int page, int pageSize);
    Task<SaleDto?> GetByIdAsync(int id);
    Task<ServiceResult<SaleDto>> CreateAsync(SaleDto dto);
    Task<ServiceResult<SaleDto>> UpdateAsync(int id, SaleDto dto);
    Task<ServiceResult<SaleDto>> UpdatePaymentStatusAsync(int saleId, PaymentStatus paymentStatus, DateTime? followUpDate, decimal? balanceAmount, PaymentMethod paymentMethod);
    Task<ServiceResult> DeleteAsync(int id);

    Task<ServiceResult<SaleReturnResultDto>> ProcessReturnAsync(CreateSaleReturnDto dto);
    Task<ServiceResult<SaleReturnResultDto>> ProcessExchangeAsync(CreateSaleExchangeDto dto);
    Task<IReadOnlyList<SaleReturnDto>> GetReturnsBySaleIdAsync(int saleId);
}
