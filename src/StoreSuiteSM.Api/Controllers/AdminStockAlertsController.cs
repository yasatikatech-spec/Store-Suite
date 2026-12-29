using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Tags("Admin")]
[Authorize]
[Route("api/admin/stock-alerts")]
public sealed class AdminStockAlertsController(
    IStockNotificationRequestService stockNotificationService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AdminStockAlertGroupResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminStockAlertGroupResponse>>> GetPending()
    {
        if (!await HasAccessAsync()) return AccessDenied();
        var pending = await stockNotificationService.GetPendingAsync();
        var groups = pending
            .GroupBy(request => request.ProductItemId)
            .OrderBy(group => group.First().ProductName)
            .Select(group => new AdminStockAlertGroupResponse(
                group.Key,
                group.First().ProductName,
                group.Select(request => new AdminStockAlertResponse(
                    request.Id,
                    request.ContactValue,
                    new DateTimeOffset(DateTime.SpecifyKind(request.CreatedAt, DateTimeKind.Utc))))
                    .ToList()))
            .ToList();
        return Ok(groups);
    }

    [HttpPost("products/{productItemId:int}/mark-notified")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MarkNotified(int productItemId)
    {
        if (!await HasAccessAsync()) return AccessDenied();
        var result = await stockNotificationService.MarkProductNotifiedAsync(productItemId);
        if (!result.Succeeded)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "No pending stock alerts",
                Detail = result.Error,
                Instance = Request.Path
            });
        }

        return NoContent();
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.StockAlerts);

    private ObjectResult AccessDenied() => StatusCode(StatusCodes.Status403Forbidden, new ProblemDetails
    {
        Status = StatusCodes.Status403Forbidden,
        Title = "Access denied",
        Detail = "Your role does not have permission to manage stock alerts.",
        Instance = Request.Path
    });
}
