using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Infrastructure.MultiTenancy;

public sealed class TenantContext : ITenantContext
{
    public TenantInfo? CurrentTenant { get; private set; }
    public bool IsResolved => CurrentTenant is not null;

    public void SetTenant(TenantInfo? tenant) => CurrentTenant = tenant;
}
