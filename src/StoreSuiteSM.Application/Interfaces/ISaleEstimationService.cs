using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface ISaleEstimationService
{
    Task<PagedResult<SaleEstimationDto>> GetPagedAsync(string? search, int page, int pageSize);
    Task<SaleEstimationDto?> GetByIdAsync(int id);
    Task<ServiceResult<SaleEstimationDto>> CreateAsync(SaleEstimationDto dto);
    Task<ServiceResult<SaleEstimationDto>> UpdateAsync(SaleEstimationDto dto);
    Task<ServiceResult> DeleteAsync(int id);

    /// <summary>Marks an estimation as converted once its data has been carried over into a real
    /// Sale (the actual creation/stock-decrement happens through the normal Sale creation path -
    /// this just closes the loop on the source estimation).</summary>
    Task<ServiceResult> MarkConvertedAsync(int estimationId, int saleId);
}
