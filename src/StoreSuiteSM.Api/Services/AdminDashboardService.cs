using System.Globalization;
using StoreSuiteSM.Api.Contracts;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.DTOs.Reports;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Enums;

namespace StoreSuiteSM.Api.Services;

public sealed class AdminDashboardService(
    ISaleService saleService,
    IPurchaseOrderService purchaseOrderService,
    IExpenseService expenseService,
    IReportService reportService,
    IStoreSettingsService storeSettingsService,
    IPartnerFinanceService partnerFinanceService,
    ITenantContext tenantContext,
    IConfiguration configuration) : IAdminDashboardService
{
    public async Task<AdminDashboardResponse> GetDashboardAsync(
        string? preset = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var today = now.Date;
        var monthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var sales = await saleService.GetAllAsync(cancellationToken);
        var orders = await purchaseOrderService.GetAllAsync(cancellationToken);
        var expenses = await expenseService.GetAllAsync();
        var stockReport = await reportService.GetStockReportAsync(null, cancellationToken);
        var storeSettings = await storeSettingsService.GetAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(storeSettings.StoreUrl))
        {
            var defaultUrl = StorefrontUrlHelper.ResolveDefaultStoreUrl(configuration, tenantContext.CurrentTenant);
            if (!string.IsNullOrWhiteSpace(defaultUrl))
            {
                storeSettings.StoreUrl = defaultUrl;
                await storeSettingsService.UpdateAsync(storeSettings);
            }
        }
        var partnerSummaries = await partnerFinanceService.GetAllSummariesAsync(cancellationToken);

        var todaySales = sales.Where(sale => sale.SaleDate.Date == today).ToList();
        var monthSales = sales.Where(sale => sale.SaleDate.Date >= monthStart).ToList();
        var monthExpensesTotal = expenses
            .Where(e => e.ExpenseDate.Date >= monthStart && e.ExpenseDate.Date <= today)
            .Sum(e => e.Amount);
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

        var todayProfit = CalculateGrossProfit(todaySales);
        var monthProfit = CalculateGrossProfit(monthSales);
        var monthNetProfit = monthProfit.GrossProfit - monthExpensesTotal;
        var (receivablesTotal, receivablesOverdue) = CalculateReceivables(sales, today);
        var (payablesTotal, payablesOverdue) = CalculatePayables(orders, today);
        var recentTransactions = BuildRecentTransactions(sales, orders);

        var (periodFrom, periodTo, prevFrom, prevTo, periodLabel, prevLabel) = ResolveDateRange(preset, fromDate, toDate, today);
        var periodSales = sales.Where(s => s.SaleDate.Date >= periodFrom && s.SaleDate.Date <= periodTo).ToList();
        var prevSales = sales.Where(s => s.SaleDate.Date >= prevFrom && s.SaleDate.Date <= prevTo).ToList();
        var periodExpenses = expenses.Where(e => e.ExpenseDate.Date >= periodFrom && e.ExpenseDate.Date <= periodTo).Sum(e => e.Amount);
        var prevExpenses = expenses.Where(e => e.ExpenseDate.Date >= prevFrom && e.ExpenseDate.Date <= prevTo).Sum(e => e.Amount);
        var periodProfit = CalculateGrossProfit(periodSales);
        var prevProfit = CalculateGrossProfit(prevSales);

        var periodComparison = new DashboardPeriodComparisonResponse(
            periodLabel,
            prevLabel,
            periodSales.Sum(s => s.GrandTotal),
            prevSales.Sum(s => s.GrandTotal),
            periodSales.Count,
            prevSales.Count,
            periodProfit.GrossProfit,
            prevProfit.GrossProfit,
            periodExpenses,
            prevExpenses,
            periodProfit.GrossProfit - periodExpenses,
            prevProfit.GrossProfit - prevExpenses);

        var (topSelling, slowMoving) = BuildProductInsights(periodSales, stockReport);
        var paymentSplit = CalculatePaymentSplit(periodSales);

        return new AdminDashboardResponse(
            storeSettings.StoreUrl,
            todaySales.Sum(sale => sale.GrandTotal),
            todaySales.Count,
            todayProfit.NetSales,
            todayProfit.CostOfGoodsSold,
            todayProfit.GrossProfit,
            monthSales.Sum(sale => sale.GrandTotal),
            monthSales.Count,
            monthProfit.NetSales,
            monthProfit.CostOfGoodsSold,
            monthProfit.GrossProfit,
            monthExpensesTotal,
            monthNetProfit,
            receivablesTotal,
            receivablesOverdue,
            payablesTotal,
            payablesOverdue,
            pendingOrders.Count,
            pendingOrders.Sum(order => order.TotalAmount),
            lowStockItems.Count,
            stockReport.Count,
            stockReport.Sum(item => item.StockValue),
            walletBalance,
            walletPendingCredit,
            walletBalance - walletPendingCredit,
            periodComparison,
            salesMonthlyTrend,
            purchasesMonthlyTrend,
            categoryDistribution
                .Select(category => new DashboardCategoryResponse(
                    category.Name,
                    category.Quantity,
                    availableStockQuantity == 0 ? 0 : Math.Round(category.Quantity * 100m / availableStockQuantity, 0)))
                .ToList(),
            categorySales,
            recentTransactions,
            topSelling,
            slowMoving,
            paymentSplit);
    }

    public static (DateTime From, DateTime To, DateTime PrevFrom, DateTime PrevTo, string Label, string PrevLabel) ResolveDateRange(
        string? preset,
        DateTime? fromDate,
        DateTime? toDate,
        DateTime today)
    {
        var normalized = (preset ?? "month").Trim().ToLowerInvariant();
        if (normalized == "today")
        {
            var prev = today.AddDays(-1);
            return (today, today, prev, prev, "Today", "Yesterday");
        }
        if (normalized == "week")
        {
            var from = today.AddDays(-6);
            return (from, today, from.AddDays(-7), from.AddDays(-1), "Last 7 days", "Previous 7 days");
        }
        if (normalized == "custom" && fromDate.HasValue && toDate.HasValue)
        {
            var from = fromDate.Value.Date;
            var to = toDate.Value.Date;
            if (from > to) (from, to) = (to, from);
            var spanDays = (to - from).Days + 1;
            var prevTo = from.AddDays(-1);
            var prevFrom = prevTo.AddDays(-(spanDays - 1));
            return (from, to, prevFrom, prevTo, $"{from:dd MMM} – {to:dd MMM}", $"{prevFrom:dd MMM} – {prevTo:dd MMM}");
        }

        var monthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var prevMonthStart = monthStart.AddMonths(-1);
        var prevMonthEnd = monthStart.AddDays(-1);
        return (monthStart, today, prevMonthStart, prevMonthEnd, "This month", "Last month");
    }

    public static (IReadOnlyList<DashboardProductInsightResponse> TopSelling, IReadOnlyList<DashboardProductInsightResponse> SlowMoving) BuildProductInsights(
        IEnumerable<SaleDto> periodSales,
        IEnumerable<StockReportItemDto> stockReport,
        int limit = 5)
    {
        var salesByProduct = new Dictionary<string, (decimal Qty, decimal Revenue)>(StringComparer.OrdinalIgnoreCase);
        foreach (var sale in periodSales)
        {
            foreach (var item in sale.Items)
            {
                var netQty = Math.Max(0, item.Quantity - item.ReturnedQuantity);
                if (netQty == 0 || item.Quantity <= 0 || string.IsNullOrWhiteSpace(item.ProductItemName)) continue;

                var rev = netQty == item.Quantity
                    ? item.LineTotal
                    : Math.Round(item.LineTotal * netQty / item.Quantity, 2, MidpointRounding.AwayFromZero);

                var current = salesByProduct.GetValueOrDefault(item.ProductItemName);
                salesByProduct[item.ProductItemName] = (current.Qty + netQty, current.Revenue + rev);
            }
        }

        var stockByProduct = stockReport
            .GroupBy(s => s.ProductName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.QuantityInStock), StringComparer.OrdinalIgnoreCase);

        var topSelling = salesByProduct
            .Select(kvp => new DashboardProductInsightResponse(
                kvp.Key,
                kvp.Value.Qty,
                kvp.Value.Revenue,
                stockByProduct.GetValueOrDefault(kvp.Key)))
            .OrderByDescending(x => x.QuantitySold)
            .ThenByDescending(x => x.Revenue)
            .Take(limit)
            .ToList();

        var slowMoving = stockReport
            .Where(s => s.QuantityInStock > 0)
            .GroupBy(s => s.ProductName, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var sold = salesByProduct.GetValueOrDefault(g.Key);
                return new DashboardProductInsightResponse(
                    g.Key,
                    sold.Qty,
                    sold.Revenue,
                    g.Sum(x => x.QuantityInStock));
            })
            .OrderBy(x => x.QuantitySold)
            .ThenByDescending(x => x.StockRemaining)
            .Take(limit)
            .ToList();

        return (topSelling, slowMoving);
    }

    public static IReadOnlyList<DashboardPaymentSplitResponse> CalculatePaymentSplit(IEnumerable<SaleDto> periodSales)
    {
        var buckets = new Dictionary<string, (decimal Amount, int Count)>(StringComparer.OrdinalIgnoreCase)
        {
            ["Cash"] = (0m, 0),
            ["UPI"] = (0m, 0),
            ["Card / Bank"] = (0m, 0),
            ["Credit"] = (0m, 0),
        };

        void Add(string key, decimal amount)
        {
            if (amount <= 0m) return;
            var curr = buckets.GetValueOrDefault(key);
            buckets[key] = (curr.Amount + amount, curr.Count + 1);
        }

        foreach (var sale in periodSales)
        {
            var creditAmount = sale.PaymentStatus switch
            {
                PaymentStatus.Credit => sale.BalanceAmount ?? sale.GrandTotal,
                PaymentStatus.Partial => Math.Min(sale.GrandTotal, sale.BalanceAmount ?? 0m),
                _ => 0m
            };
            var paidAmount = Math.Max(0m, sale.GrandTotal - creditAmount);

            if (paidAmount > 0m)
            {
                var methodKey = sale.PaymentMethod switch
                {
                    PaymentMethod.Cash => "Cash",
                    PaymentMethod.Upi => "UPI",
                    PaymentMethod.BankTransfer or PaymentMethod.Cheque => "Card / Bank",
                    _ => "Other"
                };
                Add(methodKey, paidAmount);
            }

            if (creditAmount > 0m)
            {
                Add("Credit", creditAmount);
            }
        }

        var total = buckets.Values.Sum(b => b.Amount);
        return buckets
            .Select(kvp => new DashboardPaymentSplitResponse(
                kvp.Key,
                kvp.Value.Amount,
                kvp.Value.Count,
                total == 0m ? 0m : Math.Round(kvp.Value.Amount * 100m / total, 1, MidpointRounding.AwayFromZero)))
            .ToList();
    }

    public static (decimal NetSales, decimal CostOfGoodsSold, decimal GrossProfit) CalculateGrossProfit(IEnumerable<SaleDto> sales)
    {
        decimal netSales = 0m;
        decimal costOfGoodsSold = 0m;

        foreach (var sale in sales)
        {
            foreach (var item in sale.Items)
            {
                var netQty = Math.Max(0, item.Quantity - item.ReturnedQuantity);
                if (netQty == 0 || item.Quantity <= 0) continue;

                var itemNetSales = netQty == item.Quantity
                    ? item.LineTotal
                    : Math.Round(item.LineTotal * netQty / item.Quantity, 2, MidpointRounding.AwayFromZero);

                netSales += itemNetSales;
                costOfGoodsSold += netQty * item.UnitCost;
            }
        }

        return (netSales, costOfGoodsSold, netSales - costOfGoodsSold);
    }

    public static (decimal Total, decimal Overdue) CalculateReceivables(IEnumerable<SaleDto> sales, DateTime today)
    {
        decimal total = 0m;
        decimal overdue = 0m;

        foreach (var sale in sales)
        {
            var balance = sale.BalanceAmount ?? 0m;
            if (sale.PaymentStatus == PaymentStatus.Received || balance <= 0m) continue;

            total += balance;
            if (sale.FollowUpDate.HasValue && sale.FollowUpDate.Value.Date < today.Date)
            {
                overdue += balance;
            }
        }

        return (total, overdue);
    }

    public static (decimal Total, decimal Overdue) CalculatePayables(IEnumerable<PurchaseOrderDto> orders, DateTime today)
    {
        decimal total = 0m;
        decimal overdue = 0m;

        foreach (var order in orders)
        {
            var balance = order.BalanceAmount ?? 0m;
            if (order.Status == PurchaseOrderStatus.Cancelled || order.PaymentStatus == SupplierPaymentStatus.Paid || balance <= 0m)
                continue;

            total += balance;
            if (order.FollowUpDate.HasValue && order.FollowUpDate.Value.Date < today.Date)
            {
                overdue += balance;
            }
        }

        return (total, overdue);
    }

    public static IReadOnlyList<DashboardRecentTransactionResponse> BuildRecentTransactions(
        IEnumerable<SaleDto> sales,
        IEnumerable<PurchaseOrderDto> orders,
        int limit = 10)
    {
        var saleTx = sales.Select(s => new DashboardRecentTransactionResponse(
            "Sale",
            s.InvoiceNumber,
            s.CustomerName,
            s.SaleDate,
            s.GrandTotal,
            s.PaymentStatus.ToString(),
            "/sales"));

        var purchaseTx = orders
            .Where(o => o.Status != PurchaseOrderStatus.Cancelled)
            .Select(o => new DashboardRecentTransactionResponse(
                "Purchase",
                o.OrderNumber,
                o.SupplierName,
                o.OrderDate,
                o.TotalAmount,
                o.Status.ToString(),
                "/purchase-orders"));

        return saleTx
            .Concat(purchaseTx)
            .OrderByDescending(t => t.Date)
            .Take(limit)
            .ToList();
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
