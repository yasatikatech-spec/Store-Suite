using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Domain.Entities;

public class Coupon : BaseEntity
{
    // Always stored/matched uppercase - codes are case-insensitive from the customer's side.
    public string Code { get; set; } = string.Empty;

    public CouponDiscountType DiscountType { get; set; } = CouponDiscountType.Percentage;
    public decimal DiscountValue { get; set; }

    // All optional - null means no restriction on that dimension.
    public decimal? MinOrderAmount { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public int? MaxUsageCount { get; set; }

    public int UsageCount { get; set; }
    public bool IsActive { get; set; } = true;
}
