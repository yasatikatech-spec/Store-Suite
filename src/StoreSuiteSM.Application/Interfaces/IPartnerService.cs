using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface IPartnerService
{
    Task<IReadOnlyList<PartnerDto>> GetAllAsync();
    Task<PartnerDto?> GetByIdAsync(int id);

    /// <summary>Users not yet linked to any partner, for the "select existing user" picker.</summary>
    Task<IReadOnlyList<PartnerUserOptionDto>> GetAvailableUsersAsync();

    Task<ServiceResult<PartnerCreationResultDto>> CreateAsync(CreatePartnerDto dto);
    Task<ServiceResult<PartnerDto>> UpdateAsync(UpdatePartnerDto dto);
    Task<ServiceResult> UpdateDefaultPurchaseSharesAsync(IReadOnlyList<DefaultPartnerShareDto> shares);
    Task<ServiceResult> DeleteAsync(int id);
}
