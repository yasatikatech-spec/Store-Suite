using System.Reflection;
using StoreSuiteSM.Application.DTOs;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Application.Mapping;
using StoreSuiteSM.Application.Services;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Domain.Enums;
using StoreSuiteSM.Domain.Interfaces;

// Dependency-free service regression checks: dotnet run --project tests/PurchaseOrderCorrectionChecks
var checks = new (string Name, Action<Fixture> Arrange, bool Success, Action<Fixture>? Verify)[]
{
    ("Received quantity correction preserves prior stock adjustments", f => {
        f.Batch.QuantityRemaining = 8;
        f.Input.Items[0].Quantity = 12;
        f.Input.PartnerShares[0].NewAmount = 120;
    }, true, f => Assert(f.Batch.QuantityRemaining == 10 && f.Batch.QuantityPurchased == 12, "stock delta")),
    ("Received product replacement updates existing batch", f => f.Input.Items[0].ProductItemId = 2,
        true, f => Assert(f.Batch.ProductItemId == 2 && f.Order.Items.Single().ProductItemId == 2, "product assignment")),
    ("Received cost and prices update batch", f => {
        f.Input.Items[0].UnitCost = 12;
        f.Input.Items[0].SellingPrice = 24;
        f.Input.Items[0].DeliveryCharge = 3;
        f.Input.PartnerShares[0].NewAmount = 120;
    }, true, f => Assert(f.Batch.CostPrice == 12 && f.Batch.UnitPrice == 28, "batch pricing")),
    ("Current batch prices prefill old orders", _ => {}, true,
        f => Assert(f.Input.Items[0].SellingPrice == 20 && f.Input.Items[0].DeliveryCharge == 2, "current pricing")),
    ("Sold batches permit future selling price correction", f => {
        f.AddSale(); f.Input.Items[0].SellingPrice = 30;
    }, true, f => Assert(f.Batch.UnitPrice == 33 && f.Batch.SaleItems.Single().UnitPrice == 23, "sale price snapshot")),
    ("Sold costs cannot be rewritten", f => { f.AddSale(); f.Input.Items[0].UnitCost = 9; }, false, null),
    ("Sold quantities cannot be rewritten", f => { f.AddSale(); f.Input.Items[0].Quantity = 11; }, false, null),
    ("Sold charges cannot be rewritten", f => { f.AddSale(); f.Input.Items[0].DeliveryCharge = 3; }, false, null),
    ("Sold product cannot be reassigned", f => { f.AddSale(); f.Input.Items[0].ProductItemId = 2; }, false, null),
    ("Sold partner funding cannot be rewritten", f => { f.AddSale(); f.Input.PartnerShares[0].NewAmount = 90; }, false, null),
    ("Estimated product cannot be reassigned", f => {
        f.Estimates.Add(new SaleEstimation { Items = new List<SaleEstimationItem> { new() { ProductBatchId = 100 } } });
        f.Input.Items[0].ProductItemId = 2;
    }, false, null),
    ("Adjusted product cannot be reassigned", f => {
        f.Corrections.Add(new StockCorrection { ProductBatchId = 100 }); f.Input.Items[0].ProductItemId = 2;
    }, false, null),
    ("Remaining stock cannot become negative", f => {
        f.Batch.QuantityRemaining = 2; f.Input.Items[0].Quantity = 1;
    }, false, null),
    ("Unknown line IDs rejected", f => f.Input.Items[0].Id = 999, false, null),
    ("Duplicate line IDs rejected", f => f.Input.Items.Add(f.Input.Items[0]), false, null),
    ("Received lines cannot be added", f => f.Input.Items.Add(new PurchaseOrderItemDto {
        ProductItemId = 2, Quantity = 1, UnitCost = 1
    }), false, null),
    ("Empty order rejected", f => f.Input.Items.Clear(), false, null),
    ("Missing received price rejected", f => f.Input.Items[0].SellingPrice = null, false, null),
    ("Negative price rejected", f => f.Input.Items[0].SellingPrice = -1, false, null),
    ("Unknown product rejected", f => f.Input.Items[0].ProductItemId = 999, false, null),
    ("Cancelled orders rejected", f => f.Order.Status = PurchaseOrderStatus.Cancelled, false, null),
    ("Draft orders still editable", f => {
        f.Order.Status = PurchaseOrderStatus.Draft; f.Order.Items.Single().Batch = null;
        f.Input.Items[0].Quantity = 12; f.Input.PartnerShares[0].NewAmount = 120;
    }, true, f => Assert(f.Order.Items.Single().Quantity == 12 && f.Batch.QuantityPurchased == 10, "draft stock unchanged")),
    ("Funding errors leave inventory unchanged", f => {
        f.Input.Items[0].Quantity = 12; f.Input.PartnerShares[0].NewAmount = 200;
    }, false, null),
};

foreach (var check in checks)
{
    var fixture = new Fixture();
    check.Arrange(fixture);
    var before = (fixture.Batch.QuantityPurchased, fixture.Batch.QuantityRemaining, fixture.Batch.ProductItemId,
        fixture.Batch.CostPrice, fixture.Batch.UnitPrice);
    var result = await fixture.Service.UpdateAsync(fixture.Input);
    Assert(result.Succeeded == check.Success, $"{check.Name}: {result.Error}");
    Assert(fixture.Saves == (check.Success ? 1 : 0), $"{check.Name}: unexpected save count");
    if (!check.Success)
        Assert(before == (fixture.Batch.QuantityPurchased, fixture.Batch.QuantityRemaining, fixture.Batch.ProductItemId,
            fixture.Batch.CostPrice, fixture.Batch.UnitPrice), $"{check.Name}: failed correction mutated stock");
    check.Verify?.Invoke(fixture);
    Console.WriteLine($"PASS {check.Name}");
}
Console.WriteLine($"{checks.Length} checks passed.");

static void Assert(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

sealed class Fixture
{
    public ProductBatch Batch { get; }
    public PurchaseOrder Order { get; }
    public PurchaseOrderDto Input { get; }
    public List<SaleEstimation> Estimates { get; } = new();
    public List<StockCorrection> Corrections { get; } = new();
    public PurchaseOrderService Service { get; }
    public int Saves { get; private set; }

    public Fixture()
    {
        var product = new ProductItem { Id = 1, Name = "Original product" };
        var partner = new Partner { Id = 1, Name = "Partner" };
        Batch = new ProductBatch { Id = 100, ProductItemId = 1, ProductItem = product, PurchaseOrderItemId = 10,
            QuantityPurchased = 10, QuantityRemaining = 10, CostPrice = 10, UnitPrice = 23, DeliveryCharge = 2, OtherCharge = 1 };
        Order = new PurchaseOrder { Id = 1, OrderNumber = "PO-1", SupplierName = "Supplier", Status = PurchaseOrderStatus.Received,
            Items = new List<PurchaseOrderItem> { new() { Id = 10, ProductItemId = 1, ProductItem = product,
                Quantity = 10, UnitCost = 10, Batch = Batch } },
            PartnerShares = new List<PurchaseOrderPartner> { new() { PartnerId = 1, Partner = partner, SharePercentage = 100, NewAmount = 100 } } };
        Input = Order.ToDto();
        var orders = Stub.Create<IPurchaseOrderRepository>((name, _) => name switch {
            "GetByIdWithItemsAsync" => Task.FromResult<PurchaseOrder?>(Order),
            "FindAsync" => Task.FromResult<IReadOnlyList<PurchaseOrder>>(Array.Empty<PurchaseOrder>()),
            "Update" => null,
            _ => throw new Exception(name)
        });
        var products = Stub.Create<IProductItemRepository>((name, args) => name == "GetByIdAsync"
            ? Task.FromResult<ProductItem?>((int)args![0]! switch { 1 => product, 2 => new ProductItem { Id = 2, Name = "Replacement" }, _ => null })
            : throw new Exception(name));
        var partners = Stub.Create<IPartnerRepository>((_, _) => Task.FromResult<Partner?>(partner));
        var estimates = Stub.Create<ISaleEstimationRepository>((_, _) => Task.FromResult<IReadOnlyList<SaleEstimation>>(Estimates));
        var corrections = Stub.Create<IStockCorrectionRepository>((_, _) => Task.FromResult<IReadOnlyList<StockCorrection>>(Corrections));
        var unitOfWork = Stub.Create<IUnitOfWork>((name, _) => name switch {
            "get_PurchaseOrders" => orders,
            "get_ProductItems" => products,
            "get_Partners" => partners,
            "get_SaleEstimations" => estimates,
            "get_StockCorrections" => corrections,
            "SaveChangesAsync" => Task.FromResult(++Saves),
            _ => throw new Exception(name)
        });
        var finance = Stub.Create<IPartnerFinanceService>((_, _) => Task.FromResult(1000m));
        Service = new PurchaseOrderService(unitOfWork, finance);
    }

    public void AddSale()
    {
        Batch.SaleItems.Add(new SaleItem { Quantity = 1, UnitPrice = 23 });
        Batch.QuantityRemaining = 9;
    }
}

public class Stub : DispatchProxy
{
    public Func<string, object?[]?, object?> Handler { get; set; } = null!;
    protected override object? Invoke(MethodInfo? method, object?[]? args) => Handler(method!.Name, args);
    public static T Create<T>(Func<string, object?[]?, object?> handler) where T : class
    {
        var proxy = Create<T, Stub>();
        ((Stub)(object)proxy).Handler = handler;
        return proxy;
    }
}
