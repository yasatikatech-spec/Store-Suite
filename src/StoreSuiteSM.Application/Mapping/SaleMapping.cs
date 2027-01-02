using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class SaleMapping
{
    public static SaleDto ToDto(this Sale entity) => new()
    {
        Id = entity.Id,
        InvoiceNumber = entity.InvoiceNumber,
        CustomerName = entity.CustomerName,
        SaleDate = entity.SaleDate,
        TotalAmount = entity.TotalAmount,
        TotalTaxAmount = entity.TotalTaxAmount,
        DeliveryCharge = entity.DeliveryCharge,
        RoundOffAmount = entity.RoundOffAmount,
        GrandTotal = entity.GrandTotal,
        PaymentStatus = entity.PaymentStatus,
        FollowUpDate = entity.FollowUpDate,
        BalanceAmount = entity.BalanceAmount,
        PaymentMethod = entity.PaymentMethod,
        Items = entity.Items.Select(i => i.ToDto()).ToList(),
        Expenses = entity.Expenses.Select(e => new ExpenseDto
        {
            Id = e.Id,
            CategoryId = e.CategoryId,
            CategoryName = e.Category?.Name ?? string.Empty,
            Description = e.Description,
            Amount = e.Amount,
            ExpenseDate = e.ExpenseDate,
            SaleId = e.SaleId,
            SaleInvoiceNumber = entity.InvoiceNumber
        }).ToList()
    };

    public static SaleItemDto ToDto(this SaleItem entity) => new()
    {
        Id = entity.Id,
        ProductBatchId = entity.ProductBatchId,
        BatchNumber = entity.ProductBatch?.BatchNumber ?? string.Empty,
        ProductItemName = !string.IsNullOrWhiteSpace(entity.ItemName)
            ? entity.ItemName
            : (entity.ProductBatch?.ProductItem?.Name ?? string.Empty),
        Quantity = entity.Quantity,
        UnitPrice = entity.UnitPrice,
        UnitCost = entity.UnitCost,
        Discount = entity.Discount,
        GstRate = entity.GstRate,
        TaxAmount = entity.TaxAmount,
        LineTotal = entity.LineTotal,
        ReturnedQuantity = entity.ReturnItems?.Sum(r => r.Quantity) ?? 0,
        ProductTypeName = entity.ProductBatch?.ProductItem?.ProductType?.Name ?? string.Empty,
        CategoryName = entity.ProductBatch?.ProductItem?.Category?.Name ?? string.Empty,
        AttributeValues = entity.ProductBatch?.ProductItem?.AttributeValues.ToAttributeValueDtos() ?? new List<ProductAttributeValueDto>()
    };

    public static SaleReturnDto ToDto(this SaleReturn entity) => new()
    {
        Id = entity.Id,
        SaleId = entity.SaleId,
        ReturnDate = entity.ReturnDate,
        Reason = entity.Reason,
        Type = entity.Type,
        RefundAmount = entity.RefundAmount,
        RefundMethod = entity.RefundMethod,
        NewItemsTotal = entity.NewItemsTotal,
        Items = entity.Items.Select(i => new SaleReturnItemDto
        {
            SaleItemId = i.SaleItemId,
            ProductItemName = i.SaleItem?.ProductBatch?.ProductItem?.Name ?? string.Empty,
            Quantity = i.Quantity,
            UnitPrice = i.SaleItem?.UnitPrice ?? 0
        }).ToList()
    };
}
