using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Api.Services;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Tags("SuperAdmin")]
[Route("api/superadmin")]
public sealed class SuperAdminController(
    MasterDbContext masterDb,
    ITenantProvisioningService provisioningService) : ControllerBase
{
    public const string AuthScheme = "SuperAdminCookie";
    private static readonly PasswordHasher<SuperAdminAccount> PasswordHasher = new();

    [AllowAnonymous]
    [HttpPost("auth/login")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SuperAdminSessionDto>> Login(SuperAdminLoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var account = await masterDb.SuperAdminAccounts
            .FirstOrDefaultAsync(a => a.Email.ToLower() == email && a.IsActive);

        if (account is null)
        {
            return Problem(statusCode: 401, title: "Sign-in failed", detail: "Invalid SuperAdmin email or password.");
        }

        var verify = PasswordHasher.VerifyHashedPassword(account, account.PasswordHash, request.Password);
        if (verify == PasswordVerificationResult.Failed)
        {
            return Problem(statusCode: 401, title: "Sign-in failed", detail: "Invalid SuperAdmin email or password.");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new(ClaimTypes.Name, account.DisplayName),
            new(ClaimTypes.Email, account.Email),
            new(ClaimTypes.Role, "SuperAdmin")
        };

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, AuthScheme));
        await HttpContext.SignInAsync(AuthScheme, principal, new AuthenticationProperties
        {
            IsPersistent = request.RememberMe,
            ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
        });

        return Ok(new SuperAdminSessionDto(account.Email, account.DisplayName));
    }

    [Authorize(AuthenticationSchemes = AuthScheme, Roles = "SuperAdmin")]
    [HttpGet("auth/session")]
    public ActionResult<SuperAdminSessionDto> GetSession()
    {
        var email = User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var name = User.Identity?.Name ?? "SuperAdmin";
        return Ok(new SuperAdminSessionDto(email, name));
    }

    [Authorize(AuthenticationSchemes = AuthScheme, Roles = "SuperAdmin")]
    [HttpPost("auth/logout")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(AuthScheme);
        return NoContent();
    }

    [Authorize(AuthenticationSchemes = AuthScheme, Roles = "SuperAdmin")]
    [HttpGet("tenants")]
    public async Task<ActionResult<IReadOnlyList<TenantSummaryDto>>> GetTenants(CancellationToken cancellationToken) =>
        Ok(await provisioningService.GetAllAsync(cancellationToken));

    [Authorize(AuthenticationSchemes = AuthScheme, Roles = "SuperAdmin")]
    [HttpPost("tenants")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<TenantSummaryDto>> CreateTenant(
        CreateTenantRequest request, CancellationToken cancellationToken)
    {
        var (succeeded, error, tenant) = await provisioningService.CreateTenantAsync(request, cancellationToken);
        if (!succeeded || tenant is null)
        {
            return Problem(statusCode: 400, title: "Create company failed", detail: error);
        }

        return Ok(tenant);
    }

    [Authorize(AuthenticationSchemes = AuthScheme, Roles = "SuperAdmin")]
    [HttpPut("tenants/{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<TenantSummaryDto>> UpdateTenant(
        int id, UpdateTenantRequest request, CancellationToken cancellationToken)
    {
        var (succeeded, error, tenant) = await provisioningService.UpdateTenantAsync(id, request, cancellationToken);
        if (!succeeded || tenant is null)
        {
            return Problem(statusCode: 400, title: "Update company failed", detail: error);
        }

        return Ok(tenant);
    }

    [Authorize(AuthenticationSchemes = AuthScheme, Roles = "SuperAdmin")]
    [HttpPost("tenants/{id:int}/migrate")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> MigrateTenant(int id, CancellationToken cancellationToken)
    {
        var (succeeded, error) = await provisioningService.MigrateTenantAsync(id, cancellationToken);
        if (!succeeded)
        {
            return Problem(statusCode: 400, title: "Migration failed", detail: error);
        }

        return NoContent();
    }

    public sealed record SuperAdminLoginRequest(string Email, string Password, bool RememberMe = true);
    public sealed record SuperAdminSessionDto(string Email, string DisplayName);
}
