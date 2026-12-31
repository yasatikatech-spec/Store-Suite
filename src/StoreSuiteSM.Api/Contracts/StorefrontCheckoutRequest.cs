using System.ComponentModel.DataAnnotations;

namespace StoreSuiteSM.Api.Contracts;

/// <summary>Customer details and product identifiers submitted for a storefront order.</summary>
public sealed record StorefrontCheckoutRequest
{
    /// <summary>The customer's name.</summary>
    [Required]
    public required string CustomerName { get; init; }

    /// <summary>The phone number used for order follow-up.</summary>
    [Required]
    public required string CustomerPhone { get; init; }

    /// <summary>The order's delivery address.</summary>
    [Required]
    public required string CustomerAddress { get; init; }

    /// <summary>Product identifiers and quantities. Prices and names are resolved server-side.</summary>
    [Required]
    public required List<StorefrontCheckoutItemRequest> Items { get; init; }

    /// <summary>An optional combo identifier for combo checkout.</summary>
    public int? ComboId { get; init; }

    /// <summary>The number of combo bundles requested.</summary>
    [Range(1, int.MaxValue)]
    public decimal ComboQuantity { get; init; } = 1;

    /// <summary>Optional combo-slot selections, keyed by combo item ID.</summary>
    public Dictionary<int, int>? ComboSelections { get; init; }

    /// <summary>An optional coupon code. The API validates it against current order pricing.</summary>
    public string? CouponCode { get; init; }

    /// <summary>Whether the order should be gift wrapped.</summary>
    public bool IsGiftWrap { get; init; }

    /// <summary>An optional gift message.</summary>
    [StringLength(300)]
    public string? GiftMessage { get; init; }
}

/// <summary>A product identifier and requested quantity in a storefront order.</summary>
public sealed record StorefrontCheckoutItemRequest
{
    /// <summary>The product item identifier.</summary>
    [Range(1, int.MaxValue)]
    public int ProductItemId { get; init; }

    /// <summary>The number of units requested.</summary>
    [Range(1, int.MaxValue)]
    public decimal Quantity { get; init; }
}
