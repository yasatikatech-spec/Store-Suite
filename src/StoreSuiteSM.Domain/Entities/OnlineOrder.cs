using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Domain.Entities;

// Records a guest checkout submitted through the storefront. It doesn't touch stock or the
// internal Sales/SaleItem records at submission time — the admin reviews it (via the WhatsApp
// message and this record) and creates the actual Sale, choosing batches, once the order is
// genuinely fulfilled. This avoids reserving stock for orders that never get picked up.
public class OnlineOrder : BaseEntity
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string CustomerAddress { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public OnlineOrderStatus Status { get; set; } = OnlineOrderStatus.New;

    public ICollection<OnlineOrderItem> Items { get; set; } = new List<OnlineOrderItem>();

    // Set when this order was placed as a combo Buy Now. ComboName/ComboPrice are snapshots (like
    // OnlineOrderItem's ProductName/UnitPrice) so a later edit to the combo doesn't rewrite what
    // this past order says the customer was charged. Items are still populated per constituent
    // product (for stock/fulfillment visibility), but the order's total is the flat combo price,
    // not the sum of each item's own price.
    public int? ProductComboId { get; set; }
    public string? ComboName { get; set; }
    public decimal? ComboPrice { get; set; }

    // Snapshot of the coupon applied at checkout, if any (see CouponService.ValidateAsync) - kept
    // even though it duplicates data on Coupon itself, so this order's own record of what the
    // customer was charged never changes if the coupon is later edited or deleted.
    public string? CouponCode { get; set; }
    public decimal DiscountAmount { get; set; }

    // Set at checkout - not a priced line item (this store has no gift-wrap fee concept), just a
    // flag + optional note for whoever fulfills the order to see.
    public bool IsGiftWrap { get; set; }
    public string? GiftMessage { get; set; }

    public decimal TotalAmount => Math.Max(0, (ComboPrice ?? Items.Sum(i => i.LineTotal)) - DiscountAmount);
}
