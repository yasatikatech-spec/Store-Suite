using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/roles")]
public sealed class AdminRolesController(IRolePermissionService permissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> GetAll()
    {
        if (!await HasAccessAsync()) return Forbid();
        var roles = await permissionService.GetAllRolesAsync();
        var modules = AppModule.All.Select(m => new { key = m.Key, displayName = m.DisplayName }).ToList();
        return Ok(new { roles, modules });
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<RoleDto>> Create(CreateRoleRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await permissionService.CreateRoleAsync(request.Name, request.Permissions);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Create failed", detail: result.Error);

        var created = (await permissionService.GetAllRolesAsync()).FirstOrDefault(r => r.Name == request.Name);
        return Ok(created);
    }

    [HttpPut("{id}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<RoleDto>> Update(string id, UpdateRolePermissionsRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await permissionService.UpdateRolePermissionsAsync(id, request.Permissions);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update failed", detail: result.Error);
        return Ok(await permissionService.GetRoleWithPermissionsAsync(id));
    }

    [HttpDelete("{id}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Delete(string id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await permissionService.DeleteRoleAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);
        return NoContent();
    }

    private Task<bool> HasAccessAsync() => permissionService.HasAccessAsync(User, AppModule.Roles);

    public sealed record CreateRoleRequest(string Name, List<RolePermissionItemDto> Permissions);
    public sealed record UpdateRolePermissionsRequest(List<RolePermissionItemDto> Permissions);
}
