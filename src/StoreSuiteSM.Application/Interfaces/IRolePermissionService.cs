using System.Security.Claims;
using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;

namespace StoreSuiteSM.Application.Interfaces;

public interface IRolePermissionService
{
    Task<bool> HasAccessAsync(ClaimsPrincipal user, string moduleKey);

    Task<IReadOnlyList<RoleDto>> GetAllRolesAsync();
    Task<RoleDto?> GetRoleWithPermissionsAsync(string roleId);
    Task<ServiceResult<RoleDto>> CreateRoleAsync(string name, List<RolePermissionItemDto> permissions);
    Task<ServiceResult<RoleDto>> UpdateRolePermissionsAsync(string roleId, List<RolePermissionItemDto> permissions);
    Task<ServiceResult> DeleteRoleAsync(string roleId);

    Task<IReadOnlyList<UserWithRoleDto>> GetAllUsersWithRolesAsync();
    Task<ServiceResult> AssignUserRoleAsync(string userId, string? roleName);
}
