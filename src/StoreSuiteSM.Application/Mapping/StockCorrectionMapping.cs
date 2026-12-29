using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class StockCorrectionMapping
{
    public static StockCorrectionDto ToDto(this StockCorrection entity) => new()
    {
        Id = entity.Id,
        ProductBatchId = entity.ProductBatchId,
        ProductItemId = entity.ProductBatch.ProductItemId,
        ProductItemSku = entity.ProductBatch.ProductItem?.Sku ?? string.Empty,
        ProductItemName = entity.ProductBatch.ProductItem?.Name ?? string.Empty,
        BatchNumber = entity.ProductBatch.BatchNumber,
        CorrectionDate = entity.CorrectionDate,
        QuantityDelta = entity.QuantityDelta,
        Reason = entity.Reason,
        QuantityAfter = entity.ProductBatch.QuantityRemaining
    };
}
