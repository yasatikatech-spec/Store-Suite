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
[Route("api/admin/stock-corrections")]
public sealed class AdminStockCorrectionsController(
    IStockCorrectionService stockCorrectionService,
    IProductBatchService batchService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> GetAll()
    {
        if (!await HasAccessAsync()) return Forbid();
        var corrections = await stockCorrectionService.GetAllAsync();
        var batches = await batchService.GetAllBatchesAsync();
        return Ok(new { corrections, batches });
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<StockCorrectionDto>> Create(CreateStockCorrectionDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await stockCorrectionService.CreateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Stock correction failed", detail: result.Error);
        return Ok(result.Data);
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.StockCorrections);
}
