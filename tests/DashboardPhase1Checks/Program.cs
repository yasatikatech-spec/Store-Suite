using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using StoreSuiteSM.Api.Services;
using StoreSuiteSM.Application.Authorization;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.DTOs.Reports;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Infrastructure.Export;
using StoreSuiteSM.Infrastructure.Persistence;

var failures = new List<string>();

void AssertEqual<T>(T expected, T actual, string label) where T : notnull
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        failures.Add($"{label}: expected {expected}, got {actual}");
    }
}

// 1. Gross profit uses recorded SaleItem.UnitCost and accounts for returned quantities
var sales = new List<SaleDto>
{
    new()
    {
        Id = 1,
        InvoiceNumber = "INV-001",
        CustomerName = "Walk-in",
        SaleDate = new DateTime(2026, 12, 30, 10, 0, 0, DateTimeKind.Utc),
        GrandTotal = 560m,
        PaymentStatus = PaymentStatus.Received,
        Items = new List<SaleItemDto>
        {
            new() { Quantity = 4, ReturnedQuantity = 1, UnitPrice = 200m, Discount = 40m, LineTotal = 760m, UnitCost = 110m },
        }
    }
};
// Net qty = 3 of 4 -> Net sales = 760 * 3 / 4 = 570; Cost = 3 * 110 = 330; Gross profit = 240
var gp = AdminDashboardService.CalculateGrossProfit(sales);
AssertEqual(570m, gp.NetSales, "GrossProfit.NetSales with partial return");
AssertEqual(330m, gp.CostOfGoodsSold, "GrossProfit.COGS with snapshotted UnitCost");
AssertEqual(240m, gp.GrossProfit, "GrossProfit.Profit");

// 2. Receivables: total vs overdue (FollowUpDate < today)
var today = new DateTime(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc);
var receivableSales = new List<SaleDto>
{
    new() { PaymentStatus = PaymentStatus.Credit, BalanceAmount = 500m, FollowUpDate = today.AddDays(-2) },
    new() { PaymentStatus = PaymentStatus.Partial, BalanceAmount = 300m, FollowUpDate = today.AddDays(3) },
    new() { PaymentStatus = PaymentStatus.Received, BalanceAmount = 200m, FollowUpDate = today.AddDays(-5) }
};
var (recTotal, recOverdue) = AdminDashboardService.CalculateReceivables(receivableSales, today);
AssertEqual(800m, recTotal, "Receivables.Total");
AssertEqual(500m, recOverdue, "Receivables.Overdue");

// 3. Payables: excludes Cancelled & Paid; counts overdue when FollowUpDate < today
var payableOrders = new List<PurchaseOrderDto>
{
    new() { Status = PurchaseOrderStatus.Received, PaymentStatus = SupplierPaymentStatus.Unpaid, BalanceAmount = 1200m, FollowUpDate = today.AddDays(-1) },
    new() { Status = PurchaseOrderStatus.Ordered, PaymentStatus = SupplierPaymentStatus.Partial, BalanceAmount = 400m, FollowUpDate = today },
    new() { Status = PurchaseOrderStatus.Cancelled, PaymentStatus = SupplierPaymentStatus.Unpaid, BalanceAmount = 999m, FollowUpDate = today.AddDays(-10) },
    new() { Status = PurchaseOrderStatus.Received, PaymentStatus = SupplierPaymentStatus.Paid, BalanceAmount = 100m, FollowUpDate = today.AddDays(-10) }
};
var (payTotal, payOverdue) = AdminDashboardService.CalculatePayables(payableOrders, today);
AssertEqual(1600m, payTotal, "Payables.Total");
AssertEqual(1200m, payOverdue, "Payables.Overdue");

// 4. Recent transactions: combines sales & non-cancelled purchases, sorted descending, capped at 10
var manySales = Enumerable.Range(1, 7).Select(i => new SaleDto
{
    InvoiceNumber = $"INV-{i}",
    CustomerName = $"Cust {i}",
    SaleDate = today.AddHours(i),
    GrandTotal = i * 100m,
    PaymentStatus = PaymentStatus.Received
});
var manyOrders = Enumerable.Range(1, 6).Select(i => new PurchaseOrderDto
{
    OrderNumber = $"PO-{i}",
    SupplierName = $"Sup {i}",
    OrderDate = today.AddHours(i).AddMinutes(30),
    TotalAmount = i * 50m,
    Status = i == 6 ? PurchaseOrderStatus.Cancelled : PurchaseOrderStatus.Received
});
var recent = AdminDashboardService.BuildRecentTransactions(manySales, manyOrders, 10);
AssertEqual(10, recent.Count, "RecentTransactions.Count");
AssertEqual("INV-7", recent[0].Reference, "RecentTransactions.FirstRef");

// 5. Phase 2: Date range resolution (today, week, custom)
var (tFrom, tTo, tpFrom, tpTo, _, _) = AdminDashboardService.ResolveDateRange("today", null, null, today);
AssertEqual(today, tFrom, "DateRange.Today.From");
AssertEqual(today, tTo, "DateRange.Today.To");
AssertEqual(today.AddDays(-1), tpFrom, "DateRange.Today.PrevFrom");
AssertEqual(today.AddDays(-1), tpTo, "DateRange.Today.PrevTo");

var (wFrom, wTo, wpFrom, wpTo, _, _) = AdminDashboardService.ResolveDateRange("week", null, null, today);
AssertEqual(today.AddDays(-6), wFrom, "DateRange.Week.From");
AssertEqual(today, wTo, "DateRange.Week.To");
AssertEqual(today.AddDays(-13), wpFrom, "DateRange.Week.PrevFrom");
AssertEqual(today.AddDays(-7), wpTo, "DateRange.Week.PrevTo");

// 6. Phase 2: Payment split (Cash, UPI, Card/Bank, Partial+Credit)
var splitSales = new List<SaleDto>
{
    new() { GrandTotal = 500m, PaymentStatus = PaymentStatus.Received, PaymentMethod = PaymentMethod.Cash },
    new() { GrandTotal = 300m, PaymentStatus = PaymentStatus.Received, PaymentMethod = PaymentMethod.Upi },
    new() { GrandTotal = 200m, PaymentStatus = PaymentStatus.Partial, PaymentMethod = PaymentMethod.BankTransfer, BalanceAmount = 50m }
};
var split = AdminDashboardService.CalculatePaymentSplit(splitSales);
AssertEqual(500m, split.First(s => s.Method == "Cash").Amount, "PaymentSplit.Cash");
AssertEqual(300m, split.First(s => s.Method == "UPI").Amount, "PaymentSplit.UPI");
AssertEqual(150m, split.First(s => s.Method == "Card / Bank").Amount, "PaymentSplit.CardBank");
AssertEqual(50m, split.First(s => s.Method == "Credit").Amount, "PaymentSplit.Credit");
AssertEqual(50.0m, split.First(s => s.Method == "Cash").Percentage, "PaymentSplit.CashPct");

// 7. Phase 2: Top-selling & slow-moving products
var insightSales = new List<SaleDto>
{
    new()
    {
        Items = new List<SaleItemDto>
        {
            new() { ProductItemName = "Shirt A", Quantity = 10, ReturnedQuantity = 2, LineTotal = 2000m },
            new() { ProductItemName = "Shirt B", Quantity = 3, ReturnedQuantity = 0, LineTotal = 900m }
        }
    }
};
var insightStock = new List<StockReportItemDto>
{
    new() { ProductName = "Shirt A", QuantityInStock = 5 },
    new() { ProductName = "Shirt B", QuantityInStock = 20 },
    new() { ProductName = "Shirt C", QuantityInStock = 15 }
};
var (top, slow) = AdminDashboardService.BuildProductInsights(insightSales, insightStock, 5);
AssertEqual("Shirt A", top[0].Name, "ProductInsights.TopFirst");
AssertEqual(8, top[0].QuantitySold, "ProductInsights.TopFirstQty");
AssertEqual("Shirt C", slow[0].Name, "ProductInsights.SlowFirst");
AssertEqual(0, slow[0].QuantitySold, "ProductInsights.SlowFirstQty");

// 8. Phase 3: GST calculation on Sale & SaleItem
var gstSale = new Sale
{
    InvoiceNumber = "INV-GST-1",
    DeliveryCharge = 0m,
    Items = new List<SaleItem>
    {
        new() { Quantity = 2, UnitPrice = 500m, Discount = 0m, GstRate = 18m, TaxAmount = 180m }
    }
};
AssertEqual(1000m, gstSale.TotalAmount, "GstSale.TaxableSubtotal");
AssertEqual(180m, gstSale.TotalTaxAmount, "GstSale.TotalTaxAmount");
AssertEqual(1180m, gstSale.GrandTotal, "GstSale.GrandTotal");

// 9. Phase 3: Staff role detection (Admin/Manager vs Staff-only)
var staffPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, BuiltInRoles.Staff) }, "Test"));
var adminStaffPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.Role, BuiltInRoles.Staff), new Claim(ClaimTypes.Role, BuiltInRoles.Admin) }, "Test"));
AssertEqual(true, BuiltInRoles.IsStaffOnly(staffPrincipal), "Roles.StaffOnly");
AssertEqual(false, BuiltInRoles.IsStaffOnly(adminStaffPrincipal), "Roles.AdminOverridesStaff");

// 10. Phase 3: Excel export produces non-empty xlsx bytes
var exporter = new ExcelExportService();
var xlsx = exporter.Export(new[] { new { Invoice = "INV-1", Total = 100m } }, "Sales");
if (xlsx.Length < 100) failures.Add("ExcelExport: expected valid xlsx output");

// 11. EF Core model snapshot must match ApplicationDbContext (no PendingModelChangesWarning)
var dbOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseNpgsql("Host=localhost;Database=storesuite_model_check")
    .Options;
using (var checkDb = new ApplicationDbContext(dbOptions))
{
    var hasPending = checkDb.Database.HasPendingModelChanges();
    if (hasPending)
    {
        var differ = checkDb.GetService<IMigrationsModelDiffer>();
        var migrationsAssembly = checkDb.GetService<IMigrationsAssembly>();
        var modelInitializer = checkDb.GetService<IModelRuntimeInitializer>();
        var designTimeModel = checkDb.GetService<IDesignTimeModel>().Model;
        var snapshotModel = migrationsAssembly.ModelSnapshot?.Model;
        if (snapshotModel != null) snapshotModel = modelInitializer.Initialize(snapshotModel);
        var diffs = differ.GetDifferences(snapshotModel?.GetRelationalModel(), designTimeModel.GetRelationalModel());
        foreach (var d in diffs)
        {
            var detail = d switch
            {
                AddColumnOperation ac => $"{ac.Table}.{ac.Name} ({ac.ClrType.Name})",
                DropColumnOperation dc => $"{dc.Table}.{dc.Name}",
                AlterColumnOperation alc => $"{alc.Table}.{alc.Name} ({alc.ClrType.Name} maxLen={alc.MaxLength} prec={alc.Precision} scale={alc.Scale} type={alc.ColumnType})",
                CreateTableOperation ct => ct.Name,
                DropTableOperation dt => dt.Name,
                CreateIndexOperation ci => $"{ci.Table}.{ci.Name}",
                DropIndexOperation di => $"{di.Table}.{di.Name}",
                _ => d.ToString()
            };
            Console.Error.WriteLine($"DIFF: {d.GetType().Name} -> {detail}");
        }
    }
    AssertEqual(false, hasPending, "EfCore.HasPendingModelChanges");
}

if (failures.Count > 0)
{
    Console.Error.WriteLine(string.Join(Environment.NewLine, failures));
    return 1;
}

Console.WriteLine("All DashboardPhase1Checks passed (11 checks).");
return 0;
