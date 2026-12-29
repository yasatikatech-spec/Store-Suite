using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Application.Mapping;

public static class CouponMapping
{
    public static CouponDto ToDto(this Coupon entity) => new()
    {
        Id = entity.Id,
        Code = entity.Code,
        DiscountType = entity.DiscountType,
        DiscountValue = entity.DiscountValue,
        MinOrderAmount = entity.MinOrderAmount,
        ExpiryDate = entity.ExpiryDate,
        MaxUsageCount = entity.MaxUsageCount,
        UsageCount = entity.UsageCount,
        IsActive = entity.IsActive
    };
}
