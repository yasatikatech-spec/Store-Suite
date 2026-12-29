using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface IProductBatchService
{
    Task<ProductBatchDto?> GetByIdAsync(int id);
    Task<IReadOnlyList<ProductBatchDto>> GetByProductIdAsync(int productItemId);
    Task<IReadOnlyList<ProductBatchDto>> GetSellableBatchesAsync();
    Task<IReadOnlyList<ProductBatchDto>> GetAllBatchesAsync();
    Task<ServiceResult<ProductBatchDto>> UpdatePricingAsync(int batchId, decimal sellingPrice, decimal deliveryCharge, decimal otherCharge);
}
