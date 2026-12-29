using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface IBannerService
{
    Task<IReadOnlyList<BannerDto>> GetAllOrderedAsync();
    Task<IReadOnlyList<BannerDto>> GetActiveOrderedAsync();
    Task<BannerDto?> GetByIdAsync(int id);
    Task<ServiceResult<BannerDto>> CreateAsync(BannerDto dto);
    Task<ServiceResult<BannerDto>> UpdateAsync(BannerDto dto);
    Task<ServiceResult> DeleteAsync(int id);
}
