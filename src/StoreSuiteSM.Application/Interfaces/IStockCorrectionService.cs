using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface IStockCorrectionService
{
    Task<IReadOnlyList<StockCorrectionDto>> GetAllAsync();
    Task<ServiceResult<StockCorrectionDto>> CreateAsync(CreateStockCorrectionDto dto);
}
