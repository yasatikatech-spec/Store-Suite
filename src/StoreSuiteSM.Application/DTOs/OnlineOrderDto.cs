using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Application.DTOs;

public class OnlineOrderDto
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string CustomerAddress { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public OnlineOrderStatus Status { get; set; } = OnlineOrderStatus.New;
    public decimal TotalAmount { get; set; }

    public int? ProductComboId { get; set; }
    public string? ComboName { get; set; }
    public decimal? ComboPrice { get; set; }

    public string? CouponCode { get; set; }
    public decimal DiscountAmount { get; set; }

    public bool IsGiftWrap { get; set; }
    public string? GiftMessage { get; set; }

    public List<OnlineOrderItemDto> Items { get; set; } = new();
}

public class OnlineOrderItemDto
{
    public int Id { get; set; }
    public int ProductItemId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal Quantity { get; set; }
    public decimal LineTotal { get; set; }
}

/// <summary>What the storefront submits at checkout. Product name/price are always recomputed
/// server-side from the current catalog — never trusted from the client — to prevent price
/// tampering.</summary>
public class PlaceOnlineOrderDto
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string CustomerAddress { get; set; } = string.Empty;
    public List<PlaceOnlineOrderItemDto> Items { get; set; } = new();

    /// <summary>When set, Items above is ignored entirely — the order is rebuilt server-side from
    /// this combo's own definition (never trusting client-submitted items/prices for a combo any
    /// more than for a single product).</summary>
    public int? ComboId { get; set; }
    public decimal ComboQuantity { get; set; } = 1;

    /// <summary>ComboItemId -> chosen ProductItemId, for slots where the customer swapped the
    /// default product for an admin-defined alternative. A key absent from this dictionary means
    /// "keep the slot's default product." Only the ID is trusted - the price adjustment is always
    /// looked up server-side from the combo item's own Alternatives, never taken from the client.</summary>
    public Dictionary<int, int>? ComboSelections { get; set; }

    public string? CouponCode { get; set; }

    public bool IsGiftWrap { get; set; }
    public string? GiftMessage { get; set; }
}

public class PlaceOnlineOrderItemDto
{
    public int ProductItemId { get; set; }
    public decimal Quantity { get; set; }
}
