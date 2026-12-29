using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface ICouponService
{
    Task<IReadOnlyList<CouponDto>> GetAllOrderedAsync();
    Task<CouponDto?> GetByIdAsync(int id);
    Task<ServiceResult<CouponDto>> CreateAsync(CouponDto dto);
    Task<ServiceResult<CouponDto>> UpdateAsync(CouponDto dto);
    Task<ServiceResult> DeleteAsync(int id);

    /// <summary>Checks the code exists, is active, isn't expired, hasn't hit its usage cap, and
    /// that this order meets its minimum spend - returns the computed discount if all pass.
    /// Does NOT increment usage or save - see OnlineOrderService.PlaceOrderAsync, which applies
    /// the result and increments usage as part of the same SaveChanges as the order itself, so
    /// both succeed or fail together.</summary>
    Task<ServiceResult<CouponValidationDto>> ValidateAsync(string code, decimal orderSubtotal);
}
