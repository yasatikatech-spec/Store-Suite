using System.Text;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Services;

public sealed class StorefrontCheckoutService(
    IOnlineOrderService onlineOrderService,
    IStoreSettingsService storeSettingsService) : IStorefrontCheckoutService
{
    public async Task<ServiceResult<StorefrontCheckoutResponse>> PlaceOrderAsync(
        StorefrontCheckoutRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = await onlineOrderService.PlaceOrderAsync(new PlaceOnlineOrderDto
        {
            CustomerName = request.CustomerName,
            CustomerPhone = request.CustomerPhone,
            CustomerAddress = request.CustomerAddress,
            Items = request.Items.Select(item => new PlaceOnlineOrderItemDto
            {
                ProductItemId = item.ProductItemId,
                Quantity = item.Quantity
            }).ToList(),
            ComboId = request.ComboId,
            ComboQuantity = request.ComboQuantity,
            ComboSelections = request.ComboSelections,
            CouponCode = request.CouponCode,
            IsGiftWrap = request.IsGiftWrap,
            GiftMessage = request.GiftMessage
        });

        if (!result.Succeeded)
        {
            return ServiceResult<StorefrontCheckoutResponse>.Failure(result.Error ?? "The order could not be placed.");
        }

        var order = result.Data
            ?? throw new InvalidOperationException("The online order service returned success without an order.");
        var settings = await storeSettingsService.GetAsync(cancellationToken);
        var message = BuildWhatsAppMessage(order);
        var response = new StorefrontCheckoutResponse(
            order.Id,
            order.TotalAmount,
            order.CouponCode,
            order.DiscountAmount,
            order.Items.Select(item => new StorefrontCheckoutItemResponse(
                item.ProductName,
                item.UnitPrice,
                item.Quantity,
                item.LineTotal)).ToList(),
            BuildWhatsAppUrl(settings.WhatsAppBusinessNumber, message),
            message);

        return ServiceResult<StorefrontCheckoutResponse>.Success(response);
    }

    private static string BuildWhatsAppMessage(OnlineOrderDto order)
    {
        var message = new StringBuilder();
        message.AppendLine($"New order from {order.CustomerName} ({order.CustomerPhone})");
        message.AppendLine($"Address: {order.CustomerAddress}");
        message.AppendLine();
        if (order.ProductComboId.HasValue)
        {
            message.AppendLine($"Combo: {order.ComboName}");
            foreach (var item in order.Items)
            {
                message.AppendLine($"- {item.ProductName} x{item.Quantity}");
            }

            message.AppendLine();
            message.AppendLine($"Bundle Price: {order.ComboPrice:C}");
            if (order.DiscountAmount > 0)
            {
                message.AppendLine($"Coupon ({order.CouponCode}): -{order.DiscountAmount:C}");
                message.AppendLine($"Total: {order.TotalAmount:C}");
            }
        }
        else
        {
            message.AppendLine("Items:");
            foreach (var item in order.Items)
            {
                message.AppendLine($"- {item.ProductName} x{item.Quantity} = {item.LineTotal:C}");
            }

            message.AppendLine();
            if (order.DiscountAmount > 0)
            {
                message.AppendLine($"Subtotal: {order.Items.Sum(item => item.LineTotal):C}");
                message.AppendLine($"Coupon ({order.CouponCode}): -{order.DiscountAmount:C}");
            }

            message.AppendLine($"Total: {order.TotalAmount:C}");
        }

        if (order.IsGiftWrap)
        {
            message.AppendLine();
            message.AppendLine("Gift wrap requested");
            if (!string.IsNullOrWhiteSpace(order.GiftMessage))
            {
                message.AppendLine($"Gift message: {order.GiftMessage}");
            }
        }

        return message.ToString();
    }

    private static string? BuildWhatsAppUrl(string? businessNumber, string message) =>
        string.IsNullOrWhiteSpace(businessNumber)
            ? null
            : $"https://wa.me/{businessNumber}?text={Uri.EscapeDataString(message)}";
}
