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
[Route("api/admin/sale-estimations")]
public sealed class AdminSaleEstimationsController(
    ISaleEstimationService estimationService,
    ISaleService saleService,
    IProductBatchService batchService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<SaleEstimationDto>>> GetPaged(string? search = null, int page = 1, int pageSize = 25)
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await estimationService.GetPagedAsync(search, page, Math.Clamp(pageSize, 1, 200)));
    }

    [HttpGet("lookups")]
    public async Task<ActionResult<object>> GetLookups()
    {
        if (!await HasAccessAsync()) return Forbid();
        var batches = await batchService.GetSellableBatchesAsync();
        return Ok(new { batches });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SaleEstimationDto>> GetById(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var estimation = await estimationService.GetByIdAsync(id);
        return estimation is null ? NotFound() : Ok(estimation);
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SaleEstimationDto>> Create(SaleEstimationDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await estimationService.CreateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Create estimation failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPut("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SaleEstimationDto>> Update(int id, SaleEstimationDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.Id = id;
        var result = await estimationService.UpdateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update estimation failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPost("{id:int}/convert")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<SaleDto>> ConvertToSale(int id, ConvertEstimationRequest? request = null)
    {
        if (!await HasAccessAsync()) return Forbid();
        var estimation = await estimationService.GetByIdAsync(id);
        if (estimation is null) return NotFound();
        if (estimation.Status == EstimationStatus.Converted)
        {
            return Problem(statusCode: 400, title: "Already converted", detail: "This estimation has already been converted to a sale.");
        }

        var saleDto = new SaleDto
        {
            CustomerName = estimation.CustomerName,
            SaleDate = DateTime.UtcNow,
            DeliveryCharge = estimation.DeliveryCharge,
            RoundOffAmount = estimation.RoundOffAmount,
            PaymentStatus = request?.PaymentStatus ?? PaymentStatus.Received,
            PaymentMethod = request?.PaymentMethod ?? PaymentMethod.Cash,
            Items = estimation.Items.Select(i => new SaleItemDto
            {
                ProductBatchId = i.ProductBatchId,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                Discount = i.Discount
            }).ToList()
        };

        var saleResult = await saleService.CreateAsync(saleDto);
        if (!saleResult.Succeeded || saleResult.Data is null)
        {
            return Problem(statusCode: 400, title: "Conversion failed", detail: saleResult.Error);
        }

        await estimationService.MarkConvertedAsync(id, saleResult.Data.Id);
        return Ok(saleResult.Data);
    }

    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await estimationService.DeleteAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);
        return NoContent();
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Sales);

    public sealed record ConvertEstimationRequest(
        PaymentStatus PaymentStatus = PaymentStatus.Received,
        PaymentMethod PaymentMethod = PaymentMethod.Cash);
}
