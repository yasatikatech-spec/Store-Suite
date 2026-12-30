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
    ISaleService saleService,
    IRolePermissionService rolePermissionService,
    [FromKeyedServices(ExportFormat.Excel)] IExportService excelExport) : ControllerBase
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
        if (!await HasAccessAsync() || BuiltInRoles.IsStaffOnly(User)) return Forbid();
        return Ok(await reportService.GetProfitLossReportAsync(BuildFilter(fromDate, toDate)));
    }

    [HttpGet("gst")]
    public async Task<ActionResult<IReadOnlyList<GstReportRow>>> GetGst(DateTime? fromDate = null, DateTime? toDate = null)
    {
        if (!await HasAccessAsync()) return Forbid();
        return Ok(await BuildGstRowsAsync(fromDate, toDate));
    }

    [HttpGet("export")]
    public async Task<IActionResult> ExportExcel(string tab = "sales", DateTime? fromDate = null, DateTime? toDate = null)
    {
        if (!await HasAccessAsync()) return Forbid();
        var filter = BuildFilter(fromDate, toDate);
        byte[] bytes;
        string name;

        switch (tab.Trim().ToLowerInvariant())
        {
            case "stock":
                bytes = excelExport.Export(await reportService.GetStockReportAsync(null), "Stock");
                name = "stock-report";
                break;
            case "purchases":
                bytes = excelExport.Export(await reportService.GetPurchaseReportAsync(filter), "Purchases");
                name = "purchases-report";
                break;
            case "profit-loss":
                if (BuiltInRoles.IsStaffOnly(User)) return Forbid();
                bytes = excelExport.Export(await reportService.GetProfitLossReportAsync(filter), "ProfitLoss");
                name = "profit-loss-report";
                break;
            case "gst":
                bytes = excelExport.Export(await BuildGstRowsAsync(fromDate, toDate), "GST");
                name = "gst-report";
                break;
            default:
                bytes = excelExport.Export(await reportService.GetSalesReportAsync(filter), "Sales");
                name = "sales-report";
                break;
        }

        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{name}-{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }

    private async Task<IReadOnlyList<GstReportRow>> BuildGstRowsAsync(DateTime? fromDate, DateTime? toDate)
    {
        var filter = BuildFilter(fromDate, toDate);
        var sales = await saleService.GetAllAsync();
        return sales
            .Where(s => s.SaleDate.Date >= filter.FromDate.Date && s.SaleDate.Date <= filter.ToDate.Date)
            .Select(s =>
            {
                var taxable = s.Items.Sum(i => i.LineTotal);
                var totalTax = s.TotalTaxAmount;
                var halfTax = Math.Round(totalTax / 2m, 2, MidpointRounding.AwayFromZero);
                return new GstReportRow(
                    s.InvoiceNumber,
                    s.SaleDate.ToString("yyyy-MM-dd"),
                    s.CustomerName,
                    taxable,
                    halfTax,
                    totalTax - halfTax,
                    totalTax,
                    s.GrandTotal);
            })
            .ToList();
    }

    public sealed record GstReportRow(
        string InvoiceNumber,
        string Date,
        string Customer,
        decimal TaxableAmount,
        decimal CgstAmount,
        decimal SgstAmount,
        decimal TotalTax,
        decimal GrandTotal);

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
