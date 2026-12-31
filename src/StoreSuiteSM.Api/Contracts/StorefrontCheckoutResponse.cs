namespace StoreSuiteSM.Api.Contracts;

/// <summary>Order confirmation data returned after successful storefront checkout.</summary>
public sealed record StorefrontCheckoutResponse(
    int OrderId,
    decimal TotalAmount,
    string? CouponCode,
    decimal DiscountAmount,
    IReadOnlyList<StorefrontCheckoutItemResponse> Items,
    string? WhatsAppUrl,
    string WhatsAppMessage);

/// <summary>A server-priced item included in the storefront order confirmation.</summary>
public sealed record StorefrontCheckoutItemResponse(
    string ProductName,
    decimal UnitPrice,
    decimal Quantity,
    decimal LineTotal);
