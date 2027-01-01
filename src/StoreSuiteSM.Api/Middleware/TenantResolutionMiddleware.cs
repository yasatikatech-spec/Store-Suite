using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Infrastructure.Persistence;

namespace StoreSuiteSM.Api.Middleware;

public sealed class TenantResolutionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        MasterDbContext masterDb,
        ITenantContext tenantContext)
    {
        var path = context.Request.Path;
        if (path.StartsWithSegments("/api/superadmin") || path.StartsWithSegments("/openapi") || path.StartsWithSegments("/health"))
        {
            await next(context);
            return;
        }

        var explicitSlug = context.Request.Headers["X-Tenant-Slug"].FirstOrDefault()?.Trim()
            ?? context.Request.Query["tenant"].FirstOrDefault()?.Trim();

        var host = context.Request.Host.Host;

        if (!string.IsNullOrWhiteSpace(explicitSlug))
        {
            var tenant = await masterDb.Tenants
                .AsNoTracking()
                .Include(t => t.SubscriptionPlan)
                .FirstOrDefaultAsync(t => t.Slug == explicitSlug.ToLowerInvariant(), context.RequestAborted);

            if (tenant is null)
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                await context.Response.WriteAsJsonAsync(new
                {
                    title = "Company not found",
                    detail = $"No company is registered for slug '{explicitSlug}'."
                });
                return;
            }

            if (!await TrySetTenantOrRejectAsync(context, masterDb, tenantContext, tenant))
            {
                return;
            }

            if (IsStorefrontBlocked(path, tenantContext))
            {
                await WriteStorefrontDisabledAsync(context);
                return;
            }

            await next(context);
            return;
        }

        var matchedByHost = await masterDb.Tenants
            .AsNoTracking()
            .Include(t => t.SubscriptionPlan)
            .FirstOrDefaultAsync(t => t.CustomDomain == host, context.RequestAborted);

        if (matchedByHost is null && host.Contains('.') && !System.Net.IPAddress.TryParse(host, out _))
        {
            var subdomain = host.Split('.')[0].ToLowerInvariant();
            if (subdomain is not ("www" or "api" or "admin"))
            {
                matchedByHost = await masterDb.Tenants
                    .AsNoTracking()
                    .Include(t => t.SubscriptionPlan)
                    .FirstOrDefaultAsync(t => t.Slug == subdomain, context.RequestAborted);
            }
        }

        if (matchedByHost is not null)
        {
            if (!await TrySetTenantOrRejectAsync(context, masterDb, tenantContext, matchedByHost))
            {
                return;
            }

            if (IsStorefrontBlocked(path, tenantContext))
            {
                await WriteStorefrontDisabledAsync(context);
                return;
            }
        }

        await next(context);
    }

    private static readonly string[] OnlineStoreModules =
    [
        AppModule.OnlineStore,
        AppModule.Banners,
        AppModule.Combos,
        AppModule.Coupons,
        AppModule.Reviews,
        AppModule.FeedbackPhotos,
        AppModule.StockAlerts
    ];

    private static bool IsStorefrontBlocked(PathString path, ITenantContext tenantContext) =>
        path.StartsWithSegments("/api/storefront")
        && tenantContext.CurrentTenant?.AllowedModules is { } modules
        && !OnlineStoreModules.Any(m => modules.Contains(m, StringComparer.OrdinalIgnoreCase));

    private static async Task WriteStorefrontDisabledAsync(HttpContext context)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(new
        {
            title = "Online store disabled",
            detail = "The Online Store feature is not enabled on this company's subscription plan."
        });
    }

    private static async Task<bool> TrySetTenantOrRejectAsync(
        HttpContext context,
        MasterDbContext masterDb,
        ITenantContext tenantContext,
        Tenant tenant)
    {
        if (!tenant.IsActive || string.Equals(tenant.SubscriptionStatus, "Suspended", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new
            {
                title = "Company inactive",
                detail = $"The account for '{tenant.Name}' is currently suspended."
            });
            return false;
        }

        if (string.Equals(tenant.SubscriptionStatus, "Expired", StringComparison.OrdinalIgnoreCase)
            || (tenant.SubscriptionExpiresAt.HasValue && tenant.SubscriptionExpiresAt.Value < DateTime.UtcNow))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new
            {
                title = "Subscription expired",
                detail = $"The subscription for '{tenant.Name}' has expired. Please contact platform support."
            });
            return false;
        }

        var plan = tenant.SubscriptionPlan;
        if (plan is null && !string.IsNullOrWhiteSpace(tenant.PlanName))
        {
            plan = await masterDb.SubscriptionPlans
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Code == tenant.PlanName || p.Name == tenant.PlanName, context.RequestAborted);
        }

        IReadOnlyList<string>? allowedModules = null;
        if (plan is not null && !string.IsNullOrWhiteSpace(plan.EnabledModulesJson))
        {
            try
            {
                allowedModules = JsonSerializer.Deserialize<List<string>>(plan.EnabledModulesJson) ?? [];
            }
            catch
            {
                allowedModules = null;
            }
        }

        tenantContext.SetTenant(new TenantInfo(
            tenant.Id, tenant.Name, tenant.Slug, tenant.CustomDomain,
            tenant.ConnectionString, plan?.Name ?? tenant.PlanName, tenant.IsActive, allowedModules));
        return true;
    }
}
