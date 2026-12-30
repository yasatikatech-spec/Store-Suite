using StoreSuiteSM.Api.Contracts;

namespace StoreSuiteSM.Api.Services;

public interface IAdminDashboardService
{
    Task<AdminDashboardResponse> GetDashboardAsync(
        string? preset = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default);
}
