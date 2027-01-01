using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Services;

public static class StorefrontUrlHelper
{
    public static string? ResolveDefaultStoreUrl(IConfiguration configuration, TenantInfo? tenant)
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

        var baseUrl = configuration["Storefront:BaseUrl"]?.Trim().TrimEnd('/');
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(tenant.Slug))
        {
            return null;
        }

        return $"{baseUrl}/?tenant={Uri.EscapeDataString(tenant.Slug)}";
    }
}
