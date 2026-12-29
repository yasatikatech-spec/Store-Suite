using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class SaleEstimationMapping
{
    public static SaleEstimationDto ToDto(this SaleEstimation entity) => new()
    {
        Id = entity.Id,
        EstimateNumber = entity.EstimateNumber,
        CustomerName = entity.CustomerName,
        EstimateDate = entity.EstimateDate,
        TotalAmount = entity.TotalAmount,
        DeliveryCharge = entity.DeliveryCharge,
        RoundOffAmount = entity.RoundOffAmount,
        GrandTotal = entity.GrandTotal,
        Status = entity.Status,
        ConvertedSaleId = entity.ConvertedSaleId,
        ConvertedSaleInvoiceNumber = entity.ConvertedSale?.InvoiceNumber,
        Items = entity.Items.Select(i => i.ToDto()).ToList()
    };

    public static SaleEstimationItemDto ToDto(this SaleEstimationItem entity) => new()
    {
        Id = entity.Id,
        ProductBatchId = entity.ProductBatchId,
        BatchNumber = entity.ProductBatch?.BatchNumber ?? string.Empty,
        ProductItemName = entity.ProductBatch?.ProductItem?.Name ?? string.Empty,
        Quantity = entity.Quantity,
        UnitPrice = entity.UnitPrice,
        Discount = entity.Discount,
        LineTotal = entity.LineTotal,
        ProductTypeName = entity.ProductBatch?.ProductItem?.ProductType?.Name ?? string.Empty,
        AttributeValues = entity.ProductBatch?.ProductItem?.AttributeValues.ToAttributeValueDtos() ?? new List<ProductAttributeValueDto>()
    };
}
