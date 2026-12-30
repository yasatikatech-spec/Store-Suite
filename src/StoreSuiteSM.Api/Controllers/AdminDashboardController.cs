using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Api.Services;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Tags("Admin")]
[Authorize]
[Route("api/admin/dashboard")]
public sealed class AdminDashboardController(
    IAdminDashboardService dashboardService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    /// <summary>Returns the signed-in user's dashboard summary and chart data.</summary>
    [HttpGet]
    [ProducesResponseType<AdminDashboardResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AdminDashboardResponse>> GetDashboard(
        string? preset = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        if (!await rolePermissionService.HasAccessAsync(User, AppModule.Dashboard))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Access denied",
                Detail = "Your role does not have permission to view the dashboard.",
                Instance = Request.Path
            });
        }

        var data = await dashboardService.GetDashboardAsync(preset, fromDate, toDate, cancellationToken);
        if (BuiltInRoles.IsStaffOnly(User))
        {
            data = data with
            {
                TodayCostOfGoodsSold = 0m,
                TodayGrossProfit = 0m,
                MonthCostOfGoodsSold = 0m,
                MonthGrossProfit = 0m,
                MonthNetProfit = 0m,
                StockValue = 0m,
                PeriodComparison = data.PeriodComparison with
                {
                    GrossProfit = 0m,
                    PreviousGrossProfit = 0m,
                    NetProfit = 0m,
                    PreviousNetProfit = 0m
                }
            };
        }

        return Ok(data);
    }
}
