using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/online-orders")]
public sealed class AdminOnlineOrdersController(
    IOnlineOrderService onlineOrderService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OnlineOrderDto>>> GetAll()
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await onlineOrderService.GetAllAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OnlineOrderDto>> GetById(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var order = await onlineOrderService.GetByIdAsync(id);
        return order is null ? NotFound() : Ok(order);
    }

    [HttpPut("{id:int}/status")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<OnlineOrderDto>> UpdateStatus(int id, UpdateOrderStatusRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await onlineOrderService.UpdateStatusAsync(id, request.Status);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Status update failed", detail: result.Error);
        return Ok(result.Data);
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.OnlineStore);

    public sealed record UpdateOrderStatusRequest(OnlineOrderStatus Status);
}
