using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Interfaces;

namespace StoreSuiteSM.Application.Services;

public class StockCorrectionService : IStockCorrectionService
{
    private readonly IUnitOfWork _unitOfWork;

    public StockCorrectionService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<StockCorrectionDto>> GetAllAsync()
    {
        var corrections = await _unitOfWork.StockCorrections.GetAllWithDetailsAsync();
        return corrections.Select(c => c.ToDto()).ToList();
    }

    public async Task<ServiceResult<StockCorrectionDto>> CreateAsync(CreateStockCorrectionDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Reason))
        {
            return ServiceResult<StockCorrectionDto>.Failure("Please explain why you're correcting this stock count.");
        }

        if (dto.QuantityDelta == 0)
        {
            return ServiceResult<StockCorrectionDto>.Failure("Enter a quantity greater than 0.");
        }

        var batch = await _unitOfWork.ProductBatches.GetByIdWithProductAsync(dto.ProductBatchId);
        if (batch is null)
        {
            return ServiceResult<StockCorrectionDto>.Failure("Batch not found.");
        }

        if (batch.QuantityRemaining + dto.QuantityDelta < 0)
        {
            return ServiceResult<StockCorrectionDto>.Failure(
                $"That would take this batch below zero — only {batch.QuantityRemaining} remaining.");
        }

        batch.QuantityRemaining += dto.QuantityDelta;
        batch.UpdatedAt = DateTime.UtcNow;
        _unitOfWork.ProductBatches.Update(batch);

        var correction = new StockCorrection
        {
            ProductBatchId = batch.Id,
            CorrectionDate = dto.CorrectionDate,
            QuantityDelta = dto.QuantityDelta,
            Reason = dto.Reason.Trim()
        };
        await _unitOfWork.StockCorrections.AddAsync(correction);

        await _unitOfWork.SaveChangesAsync();

        correction.ProductBatch = batch;
        return ServiceResult<StockCorrectionDto>.Success(correction.ToDto());
    }
}
