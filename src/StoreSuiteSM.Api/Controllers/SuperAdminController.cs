using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Api.Services;
using StoreSuiteSM.Application.Authorization;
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
    [HttpGet("auth/antiforgery")]
    public async Task<ActionResult<AntiForgeryTokenResponse>> GetAntiForgeryToken([FromServices] IAntiforgery antiforgery)
    {
        var authResult = await HttpContext.AuthenticateAsync(AuthScheme);
        if (authResult.Succeeded && authResult.Principal is not null)
        {
            HttpContext.User = authResult.Principal;
        }

        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new AntiForgeryTokenResponse(
            tokens.RequestToken ?? throw new InvalidOperationException("The anti-forgery request token was not created.")));
    }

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
    [HttpGet("business-types")]
    public async Task<ActionResult<object>> GetBusinessTypes(CancellationToken cancellationToken)
    {
        var items = await masterDb.BusinessTypes
            .AsNoTracking()
            .Where(b => b.IsActive)
            .OrderBy(b => b.Id)
            .Select(b => new { id = b.Id, code = b.Code, name = b.Name, isActive = b.IsActive })
            .ToListAsync(cancellationToken);

        return Ok(items);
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
    [HttpDelete("tenants/{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> DeleteTenant(int id, CancellationToken cancellationToken)
    {
        var (succeeded, error) = await provisioningService.DeleteTenantAsync(id, cancellationToken);
        if (!succeeded)
        {
            return Problem(statusCode: 400, title: "Delete company failed", detail: error);
        }

        return NoContent();
    }

    [Authorize(AuthenticationSchemes = AuthScheme, Roles = "SuperAdmin")]
    [HttpPost("tenants/{id:int}/business-type")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<object>> AssignBusinessType(
        int id, AssignBusinessTypeRequest request, CancellationToken cancellationToken)
    {
        var (succeeded, error, tenant, seedResult) = await provisioningService.AssignBusinessTypeAndSeedAsync(
            id, request.BusinessTypeId, cancellationToken);
        if (!succeeded || tenant is null)
        {
            return Problem(statusCode: 400, title: "Assign business type failed", detail: error);
        }

        return Ok(new { tenant, seedResult });
    }

    public sealed record AssignBusinessTypeRequest(int BusinessTypeId);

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

    [Authorize(AuthenticationSchemes = AuthScheme, Roles = "SuperAdmin")]
    [HttpGet("plans")]
    public async Task<ActionResult<object>> GetPlans(CancellationToken cancellationToken)
    {
        var plans = await masterDb.SubscriptionPlans
            .AsNoTracking()
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);

        var items = plans.Select(ToPlanDto).ToList();
        var modules = AppModule.All.Select(m => new { key = m.Key, displayName = m.DisplayName }).ToList();
        return Ok(new { plans = items, modules });
    }

    [Authorize(AuthenticationSchemes = AuthScheme, Roles = "SuperAdmin")]
    [HttpPost("plans")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SubscriptionPlanDto>> CreatePlan(
        SaveSubscriptionPlanRequest request, CancellationToken cancellationToken)
    {
        var code = (string.IsNullOrWhiteSpace(request.Code) ? request.Name : request.Code).Trim();
        var name = request.Name.Trim();
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(code))
        {
            return Problem(statusCode: 400, title: "Invalid plan", detail: "Plan name is required.");
        }

        if (await masterDb.SubscriptionPlans.AnyAsync(p => p.Code.ToLower() == code.ToLower(), cancellationToken))
        {
            return Problem(statusCode: 400, title: "Duplicate plan", detail: $"Plan '{code}' already exists.");
        }

        var validKeys = AppModule.All.Select(m => m.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var modules = (request.EnabledModules ?? []).Where(m => validKeys.Contains(m)).Distinct().ToList();

        var plan = new SubscriptionPlan
        {
            Code = code,
            Name = name,
            Description = request.Description?.Trim(),
            MonthlyPrice = request.MonthlyPrice,
            IsActive = request.IsActive,
            SortOrder = request.SortOrder,
            EnabledModulesJson = JsonSerializer.Serialize(modules)
        };

        masterDb.SubscriptionPlans.Add(plan);
        await masterDb.SaveChangesAsync(cancellationToken);
        return Ok(ToPlanDto(plan));
    }

    [Authorize(AuthenticationSchemes = AuthScheme, Roles = "SuperAdmin")]
    [HttpPut("plans/{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SubscriptionPlanDto>> UpdatePlan(
        int id, SaveSubscriptionPlanRequest request, CancellationToken cancellationToken)
    {
        var plan = await masterDb.SubscriptionPlans.FindAsync([id], cancellationToken);
        if (plan is null) return NotFound();

        var validKeys = AppModule.All.Select(m => m.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var modules = (request.EnabledModules ?? []).Where(m => validKeys.Contains(m)).Distinct().ToList();

        plan.Name = request.Name.Trim();
        plan.Description = request.Description?.Trim();
        plan.MonthlyPrice = request.MonthlyPrice;
        plan.IsActive = request.IsActive;
        plan.SortOrder = request.SortOrder;
        plan.EnabledModulesJson = JsonSerializer.Serialize(modules);
        plan.UpdatedAt = DateTime.UtcNow;

        var linkedTenants = await masterDb.Tenants
            .Where(t => t.SubscriptionPlanId == id)
            .ToListAsync(cancellationToken);
        foreach (var t in linkedTenants)
        {
            t.PlanName = plan.Name;
        }

        await masterDb.SaveChangesAsync(cancellationToken);
        return Ok(ToPlanDto(plan));
    }

    private static SubscriptionPlanDto ToPlanDto(SubscriptionPlan plan)
    {
        List<string> modules;
        try
        {
            modules = JsonSerializer.Deserialize<List<string>>(plan.EnabledModulesJson) ?? [];
        }
        catch
        {
            modules = [];
        }

        return new SubscriptionPlanDto(
            plan.Id,
            plan.Code,
            plan.Name,
            plan.Description,
            plan.MonthlyPrice,
            plan.IsActive,
            plan.SortOrder,
            modules);
    }

    public sealed record SuperAdminLoginRequest(string Email, string Password, bool RememberMe = true);
    public sealed record SuperAdminSessionDto(string Email, string DisplayName);
    public sealed record SubscriptionPlanDto(
        int Id,
        string Code,
        string Name,
        string? Description,
        decimal MonthlyPrice,
        bool IsActive,
        int SortOrder,
        IReadOnlyList<string> EnabledModules);
    public sealed record SaveSubscriptionPlanRequest(
        string? Code,
        string Name,
        string? Description,
        decimal MonthlyPrice,
        bool IsActive,
        int SortOrder,
        List<string>? EnabledModules);
}
