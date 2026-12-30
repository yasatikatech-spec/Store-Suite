using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Api.Filters;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/batches")]
public sealed class AdminBatchesController(
    IProductBatchService batchService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductBatchDto>>> GetAll(int? productItemId = null)
    {
        if (!await HasAccessAsync()) return Forbid();
        var items = productItemId.HasValue
            ? await batchService.GetByProductIdAsync(productItemId.Value)
            : await batchService.GetAllBatchesAsync();
        if (BuiltInRoles.IsStaffOnly(User))
        {
            foreach (var b in items) b.CostPrice = 0m;
        }
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductBatchDto>> GetById(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var batch = await batchService.GetByIdAsync(id);
        if (batch is null) return NotFound();
        if (BuiltInRoles.IsStaffOnly(User)) batch.CostPrice = 0m;
        return Ok(batch);
    }

    [HttpPut("{id:int}/pricing")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<ProductBatchDto>> UpdatePricing(int id, UpdateBatchPricingRequest request)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await batchService.UpdatePricingAsync(id, request.SellingPrice, request.DeliveryCharge, request.OtherCharge);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update failed", detail: result.Error);
        return Ok(result.Data);
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Batches);

    public sealed record UpdateBatchPricingRequest(decimal SellingPrice, decimal DeliveryCharge, decimal OtherCharge);
}
