using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Infrastructure.Identity;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/users")]
public sealed class AdminUsersController(
    IRolePermissionService permissionService,
    UserManager<ApplicationUser> userManager) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> GetAll()
    {
        if (!await HasAccessAsync()) return Forbid();
        var users = await permissionService.GetAllUsersWithRolesAsync();
        var roles = await permissionService.GetAllRolesAsync();
        return Ok(new
        {
            users,
            roles = roles.Select(r => r.Name).ToList()
        });
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<object>> Create(CreateUserRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Problem(statusCode: 400, title: "Invalid user", detail: "Email and password are required.");
        }

        var user = new ApplicationUser { UserName = request.Email.Trim(), Email = request.Email.Trim(), EmailConfirmed = true };
        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return Problem(statusCode: 400, title: "Create user failed", detail: string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        if (!string.IsNullOrWhiteSpace(request.RoleName))
        {
            await permissionService.AssignUserRoleAsync(user.Id, request.RoleName);
        }

        return Ok(new { user.Id, user.Email, roleName = request.RoleName });
    }

    [HttpPut("{userId}/role")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> AssignRole(string userId, AssignRoleRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await permissionService.AssignUserRoleAsync(userId, request.RoleName);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Role update failed", detail: result.Error);
        return NoContent();
    }

    [HttpPut("{userId}/password")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> ResetPassword(string userId, ResetPasswordRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
        {
            return Problem(statusCode: 400, title: "Invalid password", detail: "Password must be at least 6 characters.");
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null) return NotFound();

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, token, request.NewPassword);
        if (!result.Succeeded)
        {
            return Problem(
                statusCode: 400,
                title: "Password reset failed",
                detail: string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        return NoContent();
    }

    private Task<bool> HasAccessAsync() => permissionService.HasAccessAsync(User, AppModule.Roles);

    public sealed record CreateUserRequest(string Email, string Password, string? RoleName);
    public sealed record AssignRoleRequest(string? RoleName);
    public sealed record ResetPasswordRequest(string NewPassword);
}
