using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class ProductBatchService : IProductBatchService
{
    private readonly IUnitOfWork _unitOfWork;

    public ProductBatchService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ProductBatchDto?> GetByIdAsync(int id)
    {
        var batch = await _unitOfWork.ProductBatches.GetByIdWithProductAsync(id);
        return batch?.ToDto();
    }

    public async Task<IReadOnlyList<ProductBatchDto>> GetByProductIdAsync(int productItemId)
    {
        var batches = await _unitOfWork.ProductBatches.GetByProductIdAsync(productItemId);
        return batches.Select(b => b.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<ProductBatchDto>> GetSellableBatchesAsync()
    {
        var batches = await _unitOfWork.ProductBatches.GetSellableBatchesAsync();
        return batches.Select(b => b.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<ProductBatchDto>> GetAllBatchesAsync()
    {
        var batches = await _unitOfWork.ProductBatches.GetAllBatchesAsync();
        return batches.Select(b => b.ToDto()).ToList();
    }

    public async Task<ServiceResult<ProductBatchDto>> UpdatePricingAsync(int batchId, decimal sellingPrice, decimal deliveryCharge, decimal otherCharge)
    {
        if (sellingPrice < 0 || deliveryCharge < 0 || otherCharge < 0)
        {
            return ServiceResult<ProductBatchDto>.Failure("Selling price, delivery charge, and other charge cannot be negative.");
        }

        var batch = await _unitOfWork.ProductBatches.GetByIdWithProductAsync(batchId);
        if (batch is null)
        {
            return ServiceResult<ProductBatchDto>.Failure("Batch not found.");
        }

        batch.DeliveryCharge = deliveryCharge;
        batch.OtherCharge = otherCharge;
        batch.UnitPrice = sellingPrice + deliveryCharge + otherCharge;
        batch.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.ProductBatches.Update(batch);
        await _unitOfWork.SaveChangesAsync();

        return ServiceResult<ProductBatchDto>.Success(batch.ToDto());
    }
}
