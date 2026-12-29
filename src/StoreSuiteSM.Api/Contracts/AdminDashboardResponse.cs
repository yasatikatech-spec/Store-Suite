namespace StoreSuiteSM.Api.Contracts;

/// <summary>A monthly label and value used by the dashboard trend charts.</summary>
public sealed record DashboardMonthResponse(string Label, decimal Value);

/// <summary>Available stock and its share of total available stock for a category.</summary>
public sealed record DashboardCategoryResponse(string Name, int Quantity, decimal Percentage);

/// <summary>Units sold for one product category.</summary>
public sealed record DashboardCategorySalesResponse(string Name, int QuantitySold);

/// <summary>Summary metrics and chart series shown on the admin dashboard.</summary>
public sealed record AdminDashboardResponse(
    string? StoreUrl,
    decimal TodaySalesTotal,
    int TodaySalesCount,
    decimal MonthSalesTotal,
    int MonthSalesCount,
    int PendingOrdersCount,
    decimal PendingOrdersValue,
    int LowStockCount,
    int TotalProducts,
    decimal StockValue,
    decimal WalletBalance,
    decimal WalletPendingCredit,
    decimal WalletCashBalance,
    IReadOnlyList<DashboardMonthResponse> SalesMonthlyTrend,
    IReadOnlyList<DashboardMonthResponse> PurchasesMonthlyTrend,
    IReadOnlyList<DashboardCategoryResponse> CategoryDistribution,
    IReadOnlyList<DashboardCategorySalesResponse> CategorySales);
