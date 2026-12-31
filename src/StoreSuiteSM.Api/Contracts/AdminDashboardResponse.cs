namespace StoreSuiteSM.Api.Contracts;

/// <summary>A monthly label and value used by the dashboard trend charts.</summary>
public sealed record DashboardMonthResponse(string Label, decimal Value);

/// <summary>Available stock and its share of total available stock for a category.</summary>
public sealed record DashboardCategoryResponse(string Name, decimal Quantity, decimal Percentage);

/// <summary>Units sold for one product category.</summary>
public sealed record DashboardCategorySalesResponse(string Name, decimal QuantitySold);

/// <summary>A recent sale or purchase transaction shown on the dashboard.</summary>
public sealed record DashboardRecentTransactionResponse(
    string Type,
    string Reference,
    string Party,
    DateTime Date,
    decimal Amount,
    string Status,
    string Href);

/// <summary>Top-selling or slow-moving product summary for the selected period.</summary>
public sealed record DashboardProductInsightResponse(
    string Name,
    decimal QuantitySold,
    decimal Revenue,
    decimal StockRemaining);

/// <summary>Payment method breakdown for the selected period.</summary>
public sealed record DashboardPaymentSplitResponse(
    string Method,
    decimal Amount,
    int Count,
    decimal Percentage);

/// <summary>Selected period metrics compared against the previous equivalent period.</summary>
public sealed record DashboardPeriodComparisonResponse(
    string PeriodLabel,
    string PreviousPeriodLabel,
    decimal SalesTotal,
    decimal PreviousSalesTotal,
    int SalesCount,
    int PreviousSalesCount,
    decimal GrossProfit,
    decimal PreviousGrossProfit,
    decimal ExpensesTotal,
    decimal PreviousExpensesTotal,
    decimal NetProfit,
    decimal PreviousNetProfit);

/// <summary>Summary metrics and chart series shown on the admin dashboard.</summary>
public sealed record AdminDashboardResponse(
    string? StoreUrl,
    decimal TodaySalesTotal,
    int TodaySalesCount,
    decimal TodayNetSales,
    decimal TodayCostOfGoodsSold,
    decimal TodayGrossProfit,
    decimal MonthSalesTotal,
    int MonthSalesCount,
    decimal MonthNetSales,
    decimal MonthCostOfGoodsSold,
    decimal MonthGrossProfit,
    decimal MonthExpensesTotal,
    decimal MonthNetProfit,
    decimal ReceivablesTotal,
    decimal ReceivablesOverdue,
    decimal PayablesTotal,
    decimal PayablesOverdue,
    int PendingOrdersCount,
    decimal PendingOrdersValue,
    int LowStockCount,
    int TotalProducts,
    decimal StockValue,
    decimal WalletBalance,
    decimal WalletPendingCredit,
    decimal WalletCashBalance,
    DashboardPeriodComparisonResponse PeriodComparison,
    IReadOnlyList<DashboardMonthResponse> SalesMonthlyTrend,
    IReadOnlyList<DashboardMonthResponse> PurchasesMonthlyTrend,
    IReadOnlyList<DashboardCategoryResponse> CategoryDistribution,
    IReadOnlyList<DashboardCategorySalesResponse> CategorySales,
    IReadOnlyList<DashboardRecentTransactionResponse> RecentTransactions,
    IReadOnlyList<DashboardProductInsightResponse> TopSellingProducts,
    IReadOnlyList<DashboardProductInsightResponse> SlowMovingProducts,
    IReadOnlyList<DashboardPaymentSplitResponse> PaymentSplit);
