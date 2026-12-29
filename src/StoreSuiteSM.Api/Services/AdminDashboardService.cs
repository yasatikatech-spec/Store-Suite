using System.Globalization;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Api.Services;

public sealed class AdminDashboardService(
    ISaleService saleService,
    IPurchaseOrderService purchaseOrderService,
    IReportService reportService,
    IStoreSettingsService storeSettingsService,
    IPartnerFinanceService partnerFinanceService) : IAdminDashboardService
{
    public async Task<AdminDashboardResponse> GetDashboardAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var today = now.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var sales = await saleService.GetAllAsync(cancellationToken);
        var orders = await purchaseOrderService.GetAllAsync(cancellationToken);
        var stockReport = await reportService.GetStockReportAsync(null, cancellationToken);
        var storeSettings = await storeSettingsService.GetAsync(cancellationToken);
        var partnerSummaries = await partnerFinanceService.GetAllSummariesAsync(cancellationToken);

        var todaySales = sales.Where(sale => sale.SaleDate.Date == today).ToList();
        var monthSales = sales.Where(sale => sale.SaleDate.Date >= monthStart).ToList();
        var pendingOrders = orders
            .Where(order => order.Status is PurchaseOrderStatus.Draft or PurchaseOrderStatus.Ordered)
            .ToList();
        var lowStockItems = stockReport.Where(item => item.IsBelowReorderLevel).ToList();

        var trendStart = monthStart.AddMonths(-5);
        var salesMonthlyTrend = BuildMonthlyTrend(trendStart, monthStart, sales, sale => sale.SaleDate, sale => sale.GrandTotal);
        var purchasesMonthlyTrend = BuildMonthlyTrend(trendStart, monthStart, orders, order => order.OrderDate, order => order.TotalAmount);
        var categoryDistribution = stockReport
            .Where(item => item.QuantityInStock > 0)
            .GroupBy(item => string.IsNullOrWhiteSpace(item.CategoryName) ? "Uncategorised" : item.CategoryName)
            .Select(group => new { Name = group.Key, Quantity = group.Sum(item => item.QuantityInStock) })
            .OrderByDescending(group => group.Quantity)
            .ToList();
        var availableStockQuantity = categoryDistribution.Sum(category => category.Quantity);
        var categorySales = sales
            .SelectMany(sale => sale.Items)
            .GroupBy(item => string.IsNullOrWhiteSpace(item.CategoryName) ? "Uncategorised" : item.CategoryName)
            .Select(group => new DashboardCategorySalesResponse(group.Key, group.Sum(item => item.Quantity)))
            .OrderByDescending(category => category.QuantitySold)
            .ThenBy(category => category.Name)
            .ToList();
        var walletBalance = partnerSummaries.Sum(partner => partner.AvailableToWithdraw);
        var walletPendingCredit = sales.Sum(sale => sale.BalanceAmount ?? 0m);

        return new AdminDashboardResponse(
            storeSettings.StoreUrl,
            todaySales.Sum(sale => sale.GrandTotal),
            todaySales.Count,
            monthSales.Sum(sale => sale.GrandTotal),
            monthSales.Count,
            pendingOrders.Count,
            pendingOrders.Sum(order => order.TotalAmount),
            lowStockItems.Count,
            stockReport.Count,
            stockReport.Sum(item => item.StockValue),
            walletBalance,
            walletPendingCredit,
            walletBalance - walletPendingCredit,
            salesMonthlyTrend,
            purchasesMonthlyTrend,
            categoryDistribution
                .Select(category => new DashboardCategoryResponse(
                    category.Name,
                    category.Quantity,
                    availableStockQuantity == 0 ? 0 : Math.Round(category.Quantity * 100m / availableStockQuantity, 0)))
                .ToList(),
            categorySales);
    }

    private static IReadOnlyList<DashboardMonthResponse> BuildMonthlyTrend<T>(
        DateTime trendStart,
        DateTime currentMonth,
        IEnumerable<T> items,
        Func<T, DateTime> dateSelector,
        Func<T, decimal> amountSelector)
    {
        var totalsByMonth = items
            .Where(item => dateSelector(item).Date >= trendStart)
            .GroupBy(item =>
            {
                var date = dateSelector(item);
                return new DateTime(date.Year, date.Month, 1);
            })
            .ToDictionary(group => group.Key, group => group.Sum(amountSelector));

        var months = new List<DashboardMonthResponse>();
        for (var month = trendStart; month <= currentMonth; month = month.AddMonths(1))
        {
            months.Add(new DashboardMonthResponse(
                month.ToString("MMM yyyy", CultureInfo.GetCultureInfo("en-IN")),
                totalsByMonth.GetValueOrDefault(month)));
        }

        return months;
    }
}
