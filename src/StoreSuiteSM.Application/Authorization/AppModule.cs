using System.Security.Claims;

namespace StoreSuiteSM.Application.Authorization;

public static class AppModule
{
    public const string Dashboard = "Dashboard";
    public const string ProductTypes = "ProductTypes";
    public const string Categories = "Categories";
    public const string Products = "Products";
    public const string QrLabels = "QrLabels";
    public const string Batches = "Batches";
    public const string PurchaseOrders = "PurchaseOrders";
    public const string Sales = "Sales";
    public const string OnlineStore = "OnlineStore";
    public const string Partners = "Partners";
    public const string Expenses = "Expenses";
    public const string Reports = "Reports";
    public const string ReportStock = "ReportStock";
    public const string ReportSales = "ReportSales";
    public const string ReportPurchases = "ReportPurchases";
    public const string ReportProfitLoss = "ReportProfitLoss";
    public const string ReportCashFlow = "ReportCashFlow";
    public const string ReportGst = "ReportGst";
    public const string Roles = "Roles";
    public const string Banners = "Banners";
    public const string Reviews = "Reviews";
    public const string Combos = "Combos";
    public const string FeedbackPhotos = "FeedbackPhotos";
    public const string StockAlerts = "StockAlerts";
    public const string Coupons = "Coupons";
    public const string StockCorrections = "StockCorrections";
    public const string BankTransactions = "BankTransactions";
    public const string Gst = "Gst";

    public static readonly IReadOnlyList<(string Key, string DisplayName)> All = new List<(string, string)>
    {
        (Dashboard, "Dashboard"),
        (ProductTypes, "Product Types"),
        (Categories, "Categories"),
        (Products, "Products"),
        (QrLabels, "Bulk QR Print"),
        (Batches, "Batches"),
        (StockCorrections, "Stock Corrections"),
        (PurchaseOrders, "Purchase Orders"),
        (Sales, "Sales"),
        (OnlineStore, "Online Store"),
        (Expenses, "Expenses"),
        (BankTransactions, "Bank Transactions"),
        (Reports, "Reports"),
        (Gst, "GST & Tax Invoices"),
        (ReportStock, "Report: Stock"),
        (ReportSales, "Report: Sales"),
        (ReportPurchases, "Report: Purchases"),
        (ReportProfitLoss, "Report: Profit & Loss"),
        (ReportCashFlow, "Report: Cash Flow"),
        (ReportGst, "Report: GST"),
        (Banners, "Banners"),
        (Reviews, "Product Reviews"),
        (Combos, "Product Combos"),
        (FeedbackPhotos, "Customer Feedback Photos"),
        (StockAlerts, "Stock Alerts"),
        (Coupons, "Coupons"),
        (Roles, "Roles & Users (Admin)")
    };

    /// <summary>Maps an MVC controller name to the module key that gates it. Controllers not
    /// listed here (e.g. Account) are never permission-checked.</summary>
    public static readonly IReadOnlyDictionary<string, string> ControllerToModule = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Home"] = Dashboard,
        ["ProductTypes"] = ProductTypes,
        ["Categories"] = Categories,
        ["ProductItems"] = Products,
        ["ProductBatches"] = Batches,
        ["StockCorrections"] = StockCorrections,
        ["PurchaseOrders"] = PurchaseOrders,
        ["Sales"] = Sales,
        ["OnlineOrders"] = OnlineStore,
        ["SaleEstimations"] = Sales,
        ["Expenses"] = Expenses,
        ["BankTransactions"] = BankTransactions,
        ["Reports"] = Reports,
        ["Banners"] = Banners,
        ["Roles"] = Roles,
        ["Users"] = Roles,
        ["Settings"] = Roles,
        ["MediaCleanup"] = Roles,
        ["Reviews"] = Reviews,
        ["ProductCombos"] = Combos,
        ["CustomerFeedbackPhotos"] = FeedbackPhotos,
        ["StockAlerts"] = StockAlerts,
        ["Coupons"] = Coupons
    };

    public static readonly IReadOnlySet<string> ReportSubmodules = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ReportStock, ReportSales, ReportPurchases, ReportProfitLoss, ReportCashFlow, ReportGst
    };

    public static bool IsReportSubmodule(string moduleKey) => ReportSubmodules.Contains(moduleKey);

    public static string DisplayNameFor(string moduleKey) =>
        All.FirstOrDefault(m => m.Key == moduleKey).DisplayName ?? moduleKey;
}

public static class BuiltInRoles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Staff = "Staff";

    public static readonly IReadOnlyList<string> All = new List<string> { Admin, Manager, Staff };

    public static bool IsStaffOnly(ClaimsPrincipal user) =>
        user.IsInRole(Staff) && !user.IsInRole(Admin) && !user.IsInRole(Manager);
}
