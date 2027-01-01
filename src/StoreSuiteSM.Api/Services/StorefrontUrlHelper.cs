using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Services;

public static class StorefrontUrlHelper
{
    public static string? ResolveDefaultStoreUrl(
        IConfiguration configuration,
        TenantInfo? tenant,
        string? requestOrigin = null)
    {
        if (tenant is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(tenant.CustomDomain))
        {
            var domain = tenant.CustomDomain.Trim().TrimEnd('/');
            return domain.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                   domain.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? domain
                : $"https://{domain}";
        }

        if (string.IsNullOrWhiteSpace(tenant.Slug))
        {
            return null;
        }

        var baseUrl = configuration["Storefront:BaseUrl"]?.Trim().TrimEnd('/');
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
            var normalizedRequestOrigin = requestOrigin?.Trim().TrimEnd('/');
            baseUrl = allowedOrigins
                .Select(o => o?.Trim().TrimEnd('/'))
                .FirstOrDefault(o =>
                    !string.IsNullOrWhiteSpace(o) &&
                    !o.Contains("localhost", StringComparison.OrdinalIgnoreCase) &&
                    !o.Contains("127.0.0.1", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(o, normalizedRequestOrigin, StringComparison.OrdinalIgnoreCase));
        }

        if (string.IsNullOrWhiteSpace(baseUrl) &&
            string.Equals(requestOrigin?.Trim().TrimEnd('/'), "https://store-suite.vercel.app", StringComparison.OrdinalIgnoreCase))
        {
            baseUrl = "https://store-suite-onlinestore.vercel.app";
        }

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return null;
        }

        return $"{baseUrl}/?tenant={Uri.EscapeDataString(tenant.Slug)}";
    }
}
