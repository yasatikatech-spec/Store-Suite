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
[Route("api/admin/bank-transactions")]
public sealed class AdminBankTransactionsController(
    IBankTransactionService bankService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<BankTransactionSummaryDto>> GetSummary(
        DateTime? fromDate = null,
        DateTime? toDate = null,
        BankTransactionType? type = null)
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await bankService.GetSummaryAsync(fromDate, toDate, type));
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<BankTransactionDto>> Create(CreateBankTransactionDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await bankService.CreateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Create failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPut("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<BankTransactionDto>> Update(int id, UpdateBankTransactionDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.Id = id;
        var result = await bankService.UpdateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await bankService.DeleteAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);
        return NoContent();
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.BankTransactions);
}
