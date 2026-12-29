using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Application.Interfaces;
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
        if (path.StartsWithSegments("/api/superadmin") || path.StartsWithSegments("/openapi"))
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

            if (!tenant.IsActive)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new
                {
                    title = "Company inactive",
                    detail = $"The account for '{tenant.Name}' is currently suspended."
                });
                return;
            }

            tenantContext.SetTenant(new TenantInfo(
                tenant.Id, tenant.Name, tenant.Slug, tenant.CustomDomain,
                tenant.ConnectionString, tenant.PlanName, tenant.IsActive));
            await next(context);
            return;
        }

        // Try matching by CustomDomain or subdomain if host is not a bare localhost/IP
        var matchedByHost = await masterDb.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.CustomDomain == host, context.RequestAborted);

        if (matchedByHost is null && host.Contains('.') && !System.Net.IPAddress.TryParse(host, out _))
        {
            var subdomain = host.Split('.')[0].ToLowerInvariant();
            if (subdomain is not ("www" or "api" or "admin"))
            {
                matchedByHost = await masterDb.Tenants
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Slug == subdomain, context.RequestAborted);
            }
        }

        if (matchedByHost is not null)
        {
            if (!matchedByHost.IsActive)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new
                {
                    title = "Company inactive",
                    detail = $"The account for '{matchedByHost.Name}' is currently suspended."
                });
                return;
            }

            tenantContext.SetTenant(new TenantInfo(
                matchedByHost.Id, matchedByHost.Name, matchedByHost.Slug, matchedByHost.CustomDomain,
                matchedByHost.ConnectionString, matchedByHost.PlanName, matchedByHost.IsActive));
        }

        await next(context);
    }
}
