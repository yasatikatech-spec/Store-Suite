using StoreSuiteSM.Api.Contracts;

namespace StoreSuiteSM.Api.Services;

public interface IAdminDashboardService
{
    Task<AdminDashboardResponse> GetDashboardAsync(CancellationToken cancellationToken);
}
