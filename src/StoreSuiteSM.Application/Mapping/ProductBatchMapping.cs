using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class ProductBatchMapping
{
    public static ProductBatchDto ToDto(this ProductBatch entity) => new()
    {
        Id = entity.Id,
        ProductItemId = entity.ProductItemId,
        ProductItemSku = entity.ProductItem?.Sku ?? string.Empty,
        ProductBarcode = entity.ProductItem?.Barcode,
        ProductItemName = entity.ProductItem?.Name ?? string.Empty,
        GstRate = entity.ProductItem?.GstRate ?? 0m,
        ProductTypeName = entity.ProductItem?.ProductType?.Name ?? string.Empty,
        ImageUrl = entity.ProductItem?.Images.OrderBy(i => i.DisplayOrder).FirstOrDefault()?.ImageUrl,
        BatchNumber = entity.BatchNumber,
        QuantityPurchased = entity.QuantityPurchased,
        QuantityRemaining = entity.QuantityRemaining,
        CostPrice = entity.CostPrice,
        DeliveryCharge = entity.DeliveryCharge,
        OtherCharge = entity.OtherCharge,
        UnitPrice = entity.UnitPrice,
        PurchaseDate = entity.PurchaseDate
    };
}
