using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Infrastructure.Identity;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Tags("Admin")]
[Route("api/auth")]
public sealed class AdminAuthController(
    IAntiforgery antiforgery,
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IRolePermissionService rolePermissionService,
    IStoreSettingsService storeSettingsService,
    ITenantContext tenantContext) : ControllerBase
{
    /// <summary>Creates the anti-forgery cookie and request token used by sign-in and sign-out.</summary>
    [AllowAnonymous]
    [HttpGet("antiforgery")]
    [ProducesResponseType<AntiForgeryTokenResponse>(StatusCodes.Status200OK)]
    public ActionResult<AntiForgeryTokenResponse> GetAntiForgeryToken()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);
        return Ok(new AntiForgeryTokenResponse(
            tokens.RequestToken ?? throw new InvalidOperationException("The anti-forgery request token was not created.")));
    }

    /// <summary>Authenticates an existing admin user using the shared ASP.NET Identity store.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType<AdminSessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<AdminSessionResponse>> Login(
        AdminLoginRequest request,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByNameAsync(request.Username);
        if (user is null)
        {
            return ApiProblem(StatusCodes.Status401Unauthorized, "Sign-in failed", "Invalid username or password.");
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            return ApiProblem(StatusCodes.Status423Locked, "Account temporarily locked", "Too many unsuccessful sign-in attempts. Try again later.");
        }

        if (!result.Succeeded)
        {
            return ApiProblem(StatusCodes.Status401Unauthorized, "Sign-in failed", "Invalid username or password.");
        }

        if (!(await userManager.GetRolesAsync(user)).Any())
        {
            return ApiProblem(StatusCodes.Status403Forbidden, "Account awaiting approval", "An administrator must assign a role before this account can sign in.");
        }

        await signInManager.SignInAsync(user, request.RememberMe);
        var principal = await signInManager.CreateUserPrincipalAsync(user);
        return Ok(await CreateSessionResponseAsync(principal, cancellationToken));
    }

    /// <summary>Returns the current admin identity and its enabled application modules.</summary>
    [Authorize]
    [HttpGet("session")]
    [ProducesResponseType<AdminSessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AdminSessionResponse>> GetSession(CancellationToken cancellationToken) =>
        Ok(await CreateSessionResponseAsync(User, cancellationToken));

    /// <summary>Ends the current admin cookie session.</summary>
    [Authorize]
    [HttpPost("logout")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }

    /// <summary>Registers a new account (awaits role assignment by an administrator before sign-in).</summary>
    [AllowAnonymous]
    [HttpPost("register")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            return ApiProblem(StatusCodes.Status400BadRequest, "Registration failed", "Email and password are required.");
        }

        var user = new ApplicationUser { UserName = request.Email.Trim(), Email = request.Email.Trim() };
        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            return ApiProblem(StatusCodes.Status400BadRequest, "Registration failed", string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        return Ok(new { message = "Account registered. An administrator must assign a role before you can sign in." });
    }

    /// <summary>Changes the current authenticated user's password.</summary>
    [Authorize]
    [HttpPost("change-password")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            return ApiProblem(StatusCodes.Status400BadRequest, "Password change failed", string.Join(" ", result.Errors.Select(e => e.Description)));
        }

        await signInManager.RefreshSignInAsync(user);
        return NoContent();
    }

    public sealed record RegisterRequest(string Email, string Password);
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

    private async Task<AdminSessionResponse> CreateSessionResponseAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var modules = new List<string>();
        foreach (var (moduleKey, _) in AppModule.All)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await rolePermissionService.HasAccessAsync(principal, moduleKey))
            {
                modules.Add(moduleKey);
            }
        }

        var settings = await storeSettingsService.GetAsync();
        var planHasGst = tenantContext.CurrentTenant?.AllowedModules?.Contains(AppModule.Gst, StringComparer.OrdinalIgnoreCase) == true;
        if (planHasGst && !modules.Contains(AppModule.Gst, StringComparer.OrdinalIgnoreCase))
        {
            modules.Add(AppModule.Gst);
        }
        var gstEnabled = planHasGst || settings.GstEnabled;

        return new AdminSessionResponse(
            principal.Identity?.Name ?? string.Empty,
            principal.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToList(),
            modules,
            settings.StoreName,
            settings.LogoUrl,
            gstEnabled,
            settings.Gstin);
    }

    private ObjectResult ApiProblem(int status, string title, string detail) =>
        StatusCode(status, new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = Request.Path
        });
}
