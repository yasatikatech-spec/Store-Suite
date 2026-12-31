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
[Route("api/admin/sales")]
public sealed class AdminSalesController(
    ISaleService saleService,
    IProductBatchService batchService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<SaleDto>>> GetPaged(string? search = null, int page = 1, int pageSize = 25)
    {
        if (!await HasAccessAsync()) return Forbid();
        var paged = await saleService.GetPagedAsync(search, page, Math.Clamp(pageSize, 1, 200));
        if (BuiltInRoles.IsStaffOnly(User))
        {
            foreach (var s in paged.Items) RedactSaleCosts(s);
        }
        return Ok(paged);
    }

    [HttpGet("lookups")]
    public async Task<ActionResult<object>> GetLookups()
    {
        if (!await HasAccessAsync()) return Forbid();
        var batches = await batchService.GetSellableBatchesAsync();
        if (BuiltInRoles.IsStaffOnly(User))
        {
            foreach (var b in batches) b.CostPrice = 0m;
        }
        return Ok(new { batches });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<object>> GetById(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var sale = await saleService.GetByIdAsync(id);
        if (sale is null) return NotFound();
        if (BuiltInRoles.IsStaffOnly(User)) RedactSaleCosts(sale);
        var returns = await saleService.GetReturnsBySaleIdAsync(id);
        return Ok(new { sale, returns });
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SaleDto>> Create(SaleDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await saleService.CreateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Create sale failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPut("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SaleDto>> Update(int id, SaleDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.Id = id;
        var result = await saleService.UpdateAsync(id, dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update sale failed", detail: result.Error);
        if (BuiltInRoles.IsStaffOnly(User) && result.Data is not null) RedactSaleCosts(result.Data);
        return Ok(result.Data);
    }

    [HttpPut("{id:int}/payment")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SaleDto>> UpdatePayment(int id, UpdateSalePaymentRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await saleService.UpdatePaymentStatusAsync(
            id, request.PaymentStatus, request.FollowUpDate, request.BalanceAmount, request.PaymentMethod);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Payment update failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPost("{id:int}/return")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SaleReturnResultDto>> ProcessReturn(int id, CreateSaleReturnDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.SaleId = id;
        var result = await saleService.ProcessReturnAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Return failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPost("{id:int}/exchange")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SaleReturnResultDto>> ProcessExchange(int id, CreateSaleExchangeDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.SaleId = id;
        var result = await saleService.ProcessExchangeAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Exchange failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await saleService.DeleteAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);
        return NoContent();
    }

    private static void RedactSaleCosts(SaleDto sale)
    {
        foreach (var item in sale.Items) item.UnitCost = 0m;
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Sales);

    public sealed record UpdateSalePaymentRequest(
        PaymentStatus PaymentStatus,
        DateTime? FollowUpDate,
        decimal? BalanceAmount,
        PaymentMethod PaymentMethod);
}
