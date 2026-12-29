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
[Route("api/admin/partners")]
public sealed class AdminPartnersController(
    IPartnerService partnerService,
    IPartnerFinanceService financeService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> GetOverview()
    {
        if (!await HasAccessAsync()) return Forbid();
        var partners = await partnerService.GetAllAsync();
        var summaries = await financeService.GetAllSummariesAsync();
        var wallet = await financeService.GetWalletAsync();
        var availableUsers = await partnerService.GetAvailableUsersAsync();
        var owedSettlements = await financeService.GetOwedSettlementsAsync();
        var settlementHistory = await financeService.GetSettlementHistoryAsync();
        var ledger = await financeService.GetAllLedgerEntriesAsync();

        return Ok(new
        {
            partners,
            summaries,
            wallet,
            availableUsers,
            owedSettlements,
            settlementHistory,
            ledger
        });
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PartnerFinancialDetailDto>> GetDetail(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var detail = await financeService.GetDetailAsync(id);
        return detail is null ? NotFound() : Ok(detail);
    }

    [HttpPost]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<PartnerCreationResultDto>> Create(CreatePartnerDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await partnerService.CreateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Create partner failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPut("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<ActionResult<PartnerDto>> Update(int id, UpdatePartnerDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        dto.Id = id;
        var result = await partnerService.UpdateAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update partner failed", detail: result.Error);
        return Ok(result.Data);
    }

    [HttpPut("default-shares")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> UpdateDefaultShares(List<DefaultPartnerShareDto> shares)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await partnerService.UpdateDefaultPurchaseSharesAsync(shares);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Update shares failed", detail: result.Error);
        return NoContent();
    }

    [HttpPost("withdrawals")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> RecordWithdrawal(CreatePartnerWithdrawalDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await financeService.RecordWithdrawalAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Withdrawal failed", detail: result.Error);
        return NoContent();
    }

    [HttpDelete("withdrawals/{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> DeleteWithdrawal(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await financeService.DeleteWithdrawalAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);
        return NoContent();
    }

    [HttpPost("settlements")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> RecordSettlement(RecordPartnerSettlementDto dto)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await financeService.RecordSettlementAsync(dto);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Settlement failed", detail: result.Error);
        return NoContent();
    }

    [HttpDelete("settlements/{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> DeleteSettlement(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await financeService.DeleteSettlementAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ServiceFilter(typeof(ApiAntiforgeryFilter))]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await HasAccessAsync()) return Forbid();
        var result = await partnerService.DeleteAsync(id);
        if (!result.Succeeded) return Problem(statusCode: 400, title: "Delete failed", detail: result.Error);
        return NoContent();
    }

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Partners);
}
