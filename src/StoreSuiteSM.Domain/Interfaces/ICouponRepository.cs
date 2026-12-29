using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Domain.Interfaces;

public interface ICouponRepository : IRepository<Coupon>
{
    Task<IReadOnlyList<Coupon>> GetAllOrderedAsync();

    /// <summary>Case-insensitive lookup by code - customers can type it in any case.</summary>
    Task<Coupon?> GetByCodeAsync(string code);
}
