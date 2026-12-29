namespace StoreSuiteSM.Application.Interfaces;

public sealed record TenantInfo(
    int Id,
    string Name,
    string Slug,
    string? CustomDomain,
    string ConnectionString,
    string PlanName,
    bool IsActive,
    IReadOnlyList<string>? AllowedModules = null);

public interface ITenantContext
{
    TenantInfo? CurrentTenant { get; }
    bool IsResolved { get; }
    void SetTenant(TenantInfo? tenant);
}
