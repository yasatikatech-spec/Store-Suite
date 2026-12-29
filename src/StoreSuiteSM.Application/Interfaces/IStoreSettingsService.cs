using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface IStoreSettingsService
{
    Task<StoreSettingsDto> GetAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult> UpdateAsync(StoreSettingsDto dto);
}
