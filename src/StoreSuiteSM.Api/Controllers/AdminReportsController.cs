using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.DTOs.Reports;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Api.Controllers;

[ApiController]
[Authorize]
[Tags("Admin")]
[Route("api/admin/reports")]
public sealed class AdminReportsController(
    IReportService reportService,
    IRolePermissionService rolePermissionService) : ControllerBase
{
    [HttpGet("stock")]
    public async Task<ActionResult<IReadOnlyList<StockReportItemDto>>> GetStock(int? categoryId = null)
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await reportService.GetStockReportAsync(categoryId));
    }

    [HttpGet("sales")]
    public async Task<ActionResult<IReadOnlyList<SalesReportItemDto>>> GetSales(DateTime? fromDate = null, DateTime? toDate = null)
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await reportService.GetSalesReportAsync(BuildFilter(fromDate, toDate)));
    }

    [HttpGet("purchases")]
    public async Task<ActionResult<IReadOnlyList<PurchaseReportItemDto>>> GetPurchases(DateTime? fromDate = null, DateTime? toDate = null)
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await reportService.GetPurchaseReportAsync(BuildFilter(fromDate, toDate)));
    }

    [HttpGet("profit-loss")]
    public async Task<ActionResult<IReadOnlyList<ProfitLossReportItemDto>>> GetProfitLoss(DateTime? fromDate = null, DateTime? toDate = null)
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await reportService.GetProfitLossReportAsync(BuildFilter(fromDate, toDate)));
    }

    [HttpGet("cash-flow")]
    public async Task<ActionResult<CashFlowReportDto>> GetCashFlow(DateTime? fromDate = null, DateTime? toDate = null)
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await reportService.GetCashFlowReportAsync(BuildFilter(fromDate, toDate)));
    }

    [HttpGet("partner-shares")]
    public async Task<ActionResult<IReadOnlyList<PartnerProfitShareDto>>> GetPartnerShares(DateTime? fromDate = null, DateTime? toDate = null)
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await reportService.GetPartnerProfitSharesAsync(BuildFilter(fromDate, toDate)));
    }

    [HttpGet("customer-payments")]
    public async Task<ActionResult<IReadOnlyList<PaymentReportItemDto>>> GetCustomerPayments(DateTime? fromDate = null, DateTime? toDate = null)
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await reportService.GetCustomerPaymentReportAsync(BuildFilter(fromDate, toDate)));
    }

    [HttpGet("supplier-payments")]
    public async Task<ActionResult<IReadOnlyList<PaymentReportItemDto>>> GetSupplierPayments(DateTime? fromDate = null, DateTime? toDate = null)
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await reportService.GetSupplierPaymentReportAsync(BuildFilter(fromDate, toDate)));
    }

    private static ReportFilterDto BuildFilter(DateTime? fromDate, DateTime? toDate) => new()
    {
        FromDate = fromDate ?? DateTime.UtcNow.AddDays(-30).Date,
        ToDate = toDate ?? DateTime.UtcNow.Date
    };

    private Task<bool> HasAccessAsync() => rolePermissionService.HasAccessAsync(User, AppModule.Reports);
}
