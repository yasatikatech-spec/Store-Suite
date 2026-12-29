using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Domain.Entities;

public class PurchaseOrderPartner : BaseEntity
{
    public int PurchaseOrderId { get; set; }
    public PurchaseOrder PurchaseOrder { get; set; } = null!;

    public int PartnerId { get; set; }
    public Partner Partner { get; set; } = null!;

    public decimal SharePercentage { get; set; }

    /// <summary>Portion of this partner's share (order.TotalAmount * SharePercentage / 100) that is
    /// fresh cash into the business, as opposed to profit they already earned being redeployed into
    /// this purchase instead of withdrawn. The remainder counts as reinvested — it's already
    /// reflected in their Profit total, so it must not also be added to Invested or it double-counts.
    /// Defaults to the full share amount (i.e. entirely new capital) unless explicitly lowered.</summary>
    public decimal NewAmount { get; set; }

    /// <summary>How NewAmount was actually paid in - only meaningful when NewAmount > 0.</summary>
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
}
