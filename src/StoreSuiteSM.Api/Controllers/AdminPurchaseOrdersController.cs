using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.Common;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/purchase-orders")]
public sealed class AdminPurchaseOrdersController(
    IPurchaseOrderService purchaseOrderService,
    IProductItemService productItemService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<PurchaseOrderDto>>> GetPaged(string? search = null, int page = 1, int pageSize = 25)
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await purchaseOrderService.GetPagedAsync(search, page, Math.Clamp(pageSize, 1, 200)));
    }

    [HttpGet("lookups")]
    public async Task<ActionResult<object>> GetLookups()
    {
        if (!await HasAccessAsync()) return Forbid();
        var products = await productItemService.GetAllAsync();
        var recentOrders = await purchaseOrderService.GetPagedAsync(null, 1, 500);
        var suppliers = recentOrders.Items
            .Select(o => o.SupplierName.Trim())
            .Where(s => !string.IsNullOrEmpty(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return Ok(new
        {
            products = products.Where(p => p.IsActive).Select(p => new { p.Id, p.Name, p.Sku, p.GstRate }),
            suppliers,
            partners = Array.Empty<object>()
        });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PurchaseOrderDto>> GetById(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var po = await purchaseOrderService.GetByIdAsync(id);
        return po is null ? NotFound() : Ok(po);
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<PurchaseOrderDto>> Create(PurchaseOrderDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await purchaseOrderService.CreateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Create PO failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPut("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<PurchaseOrderDto>> Update(int id, PurchaseOrderDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.Id = id;
        var result = await purchaseOrderService.UpdateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update PO failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPost("{id:int}/receive")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Receive(int id, ReceivePoRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await purchaseOrderService.ReceiveAsync(id, request.LineItems);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Receive failed", detail: result.Error);
        return NoContent();
    }

    [HttpPost("{id:int}/cancel")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Cancel(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await purchaseOrderService.CancelAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Cancel failed", detail: result.Error);
        return NoContent();
    }

    [HttpPost("{id:int}/return")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Return(int id, CreatePurchaseReturnDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.PurchaseOrderId = id;
        var result = await purchaseOrderService.ReturnAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Return failed", detail: result.Error);
        return NoContent();
    }

    [HttpPut("{id:int}/supplier-payment")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<PurchaseOrderDto>> UpdateSupplierPayment(int id, UpdateSupplierPaymentRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await purchaseOrderService.UpdateSupplierPaymentAsync(
            id, request.PaymentStatus, request.FollowUpDate, request.BalanceAmount, request.PaymentMethod);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Payment update failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await purchaseOrderService.DeleteAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);
        return NoContent();
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.PurchaseOrders);

    public sealed record ReceivePoRequest(List<ReceivePurchaseOrderLineItemDto> LineItems);
    public sealed record UpdateSupplierPaymentRequest(
        SupplierPaymentStatus PaymentStatus,
        DateTime? FollowUpDate,
        decimal? BalanceAmount,
        PaymentMethod PaymentMethod);
}
