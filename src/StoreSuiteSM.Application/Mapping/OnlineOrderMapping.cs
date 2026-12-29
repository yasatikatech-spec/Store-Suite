using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class OnlineOrderMapping
{
    public static OnlineOrderDto ToDto(this OnlineOrder entity) => new()
    {
        Id = entity.Id,
        CustomerName = entity.CustomerName,
        CustomerPhone = entity.CustomerPhone,
        CustomerAddress = entity.CustomerAddress,
        OrderDate = entity.OrderDate,
        Status = entity.Status,
        TotalAmount = entity.TotalAmount,
        ProductComboId = entity.ProductComboId,
        ComboName = entity.ComboName,
        ComboPrice = entity.ComboPrice,
        CouponCode = entity.CouponCode,
        DiscountAmount = entity.DiscountAmount,
        IsGiftWrap = entity.IsGiftWrap,
        GiftMessage = entity.GiftMessage,
        Items = entity.Items.Select(i => new OnlineOrderItemDto
        {
            Id = i.Id,
            ProductItemId = i.ProductItemId,
            ProductName = i.ProductName,
            UnitPrice = i.UnitPrice,
            Quantity = i.Quantity,
            LineTotal = i.LineTotal
        }).ToList()
    };
}
