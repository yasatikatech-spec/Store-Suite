using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class PurchaseOrderMapping
{
    public static PurchaseOrderDto ToDto(this PurchaseOrder entity) => new()
    {
        Id = entity.Id,
        OrderNumber = entity.OrderNumber,
        PurchaseInvoiceNumber = entity.PurchaseInvoiceNumber,
        SupplierName = entity.SupplierName,
        OrderDate = entity.OrderDate,
        Status = entity.Status,
        TotalAmount = entity.TotalAmount,
        TotalTaxAmount = entity.TotalTaxAmount,
        GrandTotal = entity.GrandTotal,
        PaymentStatus = entity.PaymentStatus,
        FollowUpDate = entity.FollowUpDate,
        BalanceAmount = entity.BalanceAmount,
        PaymentMethod = entity.PaymentMethod,
        Items = entity.Items.Select(i =>
        {
            var item = i.ToDto();
            item.QuantityReturned = entity.Returns.SelectMany(r => r.Items).Where(r => r.PurchaseOrderItemId == i.Id).Sum(r => r.Quantity);
            item.QuantityReturnable = Math.Max(0, Math.Min(i.Quantity - item.QuantityReturned, i.Batch?.QuantityRemaining ?? 0));
            return item;
        }).ToList(),
        Returns = entity.Returns.OrderByDescending(r => r.ReturnDate).ThenByDescending(r => r.Id).Select(r => new PurchaseReturnDto
        {
            Id = r.Id, ReturnDate = r.ReturnDate, Reason = r.Reason,
            Items = r.Items.Select(i => new PurchaseReturnItemDto
            {
                PurchaseOrderItemId = i.PurchaseOrderItemId, ProductName = i.ProductName,
                Sku = i.Sku, Quantity = i.Quantity, UnitCost = i.UnitCost
            }).ToList()
        }).ToList(),
        PartnerShares = entity.PartnerShares.Select(ps =>
        {
            var shareAmount = entity.TotalAmount * ps.SharePercentage / 100m;
            // Floored to exactly 0 below a small tolerance - New Amount is rounded to 2 decimals
            // client-side (JS floating-point) while shareAmount here is exact server-side decimal
            // arithmetic, so without this a plain fresh-cash Investment can show a spurious
            // fraction-of-a-paisa "Reinvested" amount. Mirrors PartnerFinanceService.ComputeReinvestedAmount.
            var reinvestedAmount = Math.Max(0, shareAmount - ps.NewAmount);
            return new PurchaseOrderPartnerDto
            {
                PartnerId = ps.PartnerId,
                PartnerName = ps.Partner?.Name ?? string.Empty,
                SharePercentage = ps.SharePercentage,
                NewAmount = ps.NewAmount,
                PaymentMethod = ps.PaymentMethod,
                ShareAmount = shareAmount,
                ReinvestedAmount = reinvestedAmount < 0.01m ? 0m : reinvestedAmount
            };
        }).ToList()
    };

    public static PurchaseOrderItemDto ToDto(this PurchaseOrderItem entity) => new()
    {
        Id = entity.Id,
        ProductItemId = entity.ProductItemId,
        ProductItemSku = entity.ProductItem?.Sku ?? string.Empty,
        ProductItemName = entity.ProductItem?.Name ?? string.Empty,
        Quantity = entity.Quantity,
        UnitCost = entity.UnitCost,
        GstRate = entity.GstRate,
        TaxAmount = entity.TaxAmount,
        LineTotal = entity.LineTotal,
        SellingPrice = entity.Batch is { } batch ? batch.UnitPrice - batch.DeliveryCharge - batch.OtherCharge : entity.SellingPrice,
        DeliveryCharge = entity.Batch?.DeliveryCharge ?? entity.DeliveryCharge,
        OtherCharge = entity.Batch?.OtherCharge ?? entity.OtherCharge,
        ProductTypeName = entity.ProductItem?.ProductType?.Name ?? string.Empty,
        AttributeValues = entity.ProductItem?.AttributeValues.ToAttributeValueDtos() ?? new List<ProductAttributeValueDto>()
    };
}
