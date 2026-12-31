using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Infrastructure.Identity;

public class RolePermissionService : IRolePermissionService
{
    private readonly ApplicationDbContext _context;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITenantContext _tenantContext;

    public RolePermissionService(
        ApplicationDbContext context,
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        ITenantContext tenantContext)
    {
        _context = context;
        _roleManager = roleManager;
        _userManager = userManager;
        _tenantContext = tenantContext;
    }

    public async Task<bool> HasAccessAsync(ClaimsPrincipal user, string moduleKey)
    {
        if (user.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        var isReportSub = AppModule.IsReportSubmodule(moduleKey);
        if (_tenantContext.CurrentTenant?.AllowedModules is { Count: > 0 } allowedModules)
        {
            if (isReportSub)
            {
                if (!allowedModules.Contains(AppModule.Reports, StringComparer.OrdinalIgnoreCase))
                {
                    return false;
                }

                var hasGranularReportConfig = allowedModules.Any(AppModule.IsReportSubmodule);
                if (hasGranularReportConfig && !allowedModules.Contains(moduleKey, StringComparer.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
            else if (!allowedModules.Contains(moduleKey, StringComparer.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        var roleName = user.FindFirst(ClaimTypes.Role)?.Value;
        if (roleName is null)
        {
            return false;
        }

        var role = await _roleManager.FindByNameAsync(roleName);
        if (role is null)
        {
            return false;
        }

        var permissionKey = isReportSub ? AppModule.Reports : moduleKey;
        return await _context.RolePermissions
            .AnyAsync(p => p.RoleId == role.Id && p.ModuleKey == permissionKey && p.IsEnabled);
    }

    public async Task<IReadOnlyList<RoleDto>> GetAllRolesAsync()
    {
        var roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
        var result = new List<RoleDto>();
        foreach (var role in roles)
        {
            result.Add(await BuildRoleDtoAsync(role));
        }

        return result;
    }

    public async Task<RoleDto?> GetRoleWithPermissionsAsync(string roleId)
    {
        var role = await _roleManager.FindByIdAsync(roleId);
        return role is null ? null : await BuildRoleDtoAsync(role);
    }

    public async Task<ServiceResult<RoleDto>> CreateRoleAsync(string name, List<RolePermissionItemDto> permissions)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return ServiceResult<RoleDto>.Failure("Role name is required.");
        }

        if (await _roleManager.RoleExistsAsync(name))
        {
            return ServiceResult<RoleDto>.Failure($"A role named '{name}' already exists.");
        }

        var role = new IdentityRole(name.Trim());
        var result = await _roleManager.CreateAsync(role);
        if (!result.Succeeded)
        {
            return ServiceResult<RoleDto>.Failure(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        await SavePermissionsAsync(role.Id, permissions);

        return ServiceResult<RoleDto>.Success(await BuildRoleDtoAsync(role));
    }

    public async Task<ServiceResult<RoleDto>> UpdateRolePermissionsAsync(string roleId, List<RolePermissionItemDto> permissions)
    {
        var role = await _roleManager.FindByIdAsync(roleId);
        if (role is null)
        {
            return ServiceResult<RoleDto>.Failure("Role not found.");
        }

        await SavePermissionsAsync(roleId, permissions);

        return ServiceResult<RoleDto>.Success(await BuildRoleDtoAsync(role));
    }

    public async Task<ServiceResult> DeleteRoleAsync(string roleId)
    {
        var role = await _roleManager.FindByIdAsync(roleId);
        if (role is null)
        {
            return ServiceResult.Failure("Role not found.");
        }

        if (BuiltInRoles.All.Contains(role.Name ?? string.Empty))
        {
            return ServiceResult.Failure($"The built-in '{role.Name}' role cannot be deleted.");
        }

        var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
        if (usersInRole.Count > 0)
        {
            return ServiceResult.Failure($"Cannot delete a role that still has {usersInRole.Count} user(s) assigned to it.");
        }

        var result = await _roleManager.DeleteAsync(role);
        if (!result.Succeeded)
        {
            return ServiceResult.Failure(string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        return ServiceResult.Success();
    }

    public async Task<IReadOnlyList<UserWithRoleDto>> GetAllUsersWithRolesAsync()
    {
        var users = await _userManager.Users.OrderBy(u => u.Email).ToListAsync();
        var result = new List<UserWithRoleDto>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(new UserWithRoleDto
            {
                Id = user.Id,
                Email = user.Email ?? string.Empty,
                RoleName = roles.FirstOrDefault()
            });
        }

        return result;
    }

    public async Task<ServiceResult> AssignUserRoleAsync(string userId, string? roleName)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return ServiceResult.Failure("User not found.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                return ServiceResult.Failure(string.Join(" ", removeResult.Errors.Select(e => e.Description)));
            }
        }

        if (!string.IsNullOrWhiteSpace(roleName))
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                return ServiceResult.Failure("Selected role does not exist.");
            }

            var addResult = await _userManager.AddToRoleAsync(user, roleName);
            if (!addResult.Succeeded)
            {
                return ServiceResult.Failure(string.Join(" ", addResult.Errors.Select(e => e.Description)));
            }
        }

        return ServiceResult.Success();
    }

    private async Task SavePermissionsAsync(string roleId, List<RolePermissionItemDto> permissions)
    {
        var existing = await _context.RolePermissions.Where(p => p.RoleId == roleId).ToListAsync();
        _context.RolePermissions.RemoveRange(existing);

        foreach (var moduleKey in AppModule.All.Select(m => m.Key))
        {
            var isEnabled = permissions.FirstOrDefault(p => p.ModuleKey == moduleKey)?.IsEnabled ?? false;
            _context.RolePermissions.Add(new RolePermission
            {
                RoleId = roleId,
                ModuleKey = moduleKey,
                IsEnabled = isEnabled
            });
        }

        await _context.SaveChangesAsync();
    }

    private async Task<RoleDto> BuildRoleDtoAsync(IdentityRole role)
    {
        var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
        var permissions = await _context.RolePermissions.Where(p => p.RoleId == role.Id).ToListAsync();

        return new RoleDto
        {
            Id = role.Id,
            Name = role.Name ?? string.Empty,
            IsBuiltIn = BuiltInRoles.All.Contains(role.Name ?? string.Empty),
            UserCount = usersInRole.Count,
            Permissions = AppModule.All.Select(m => new RolePermissionItemDto
            {
                ModuleKey = m.Key,
                ModuleDisplayName = m.DisplayName,
                IsEnabled = permissions.Any(p => p.ModuleKey == m.Key && p.IsEnabled)
            }).ToList()
        };
    }
}
