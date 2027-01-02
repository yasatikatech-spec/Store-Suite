using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Infrastructure.MultiTenancy;
using StoreSuiteSM.Infrastructure.Persistence;
using StoreSuiteSM.Infrastructure.Services;

var failures = new List<string>();

void Assert(bool condition, string message)
{
    if (!condition) failures.Add(message);
}

// 1. Verify EF Core model snapshot matches ApplicationDbContext (0 pending model changes)
var npgsqlOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseNpgsql("Host=localhost;Database=storesuite_model_check;Username=postgres;Password=postgres")
    .Options;

using (var db = new ApplicationDbContext(npgsqlOptions))
{
    var hasPending = db.Database.HasPendingModelChanges();
    if (hasPending)
    {
        var sp = db.GetInfrastructure();
        var differ = sp.GetRequiredService<Microsoft.EntityFrameworkCore.Migrations.IMigrationsModelDiffer>();
        var snapshot = sp.GetRequiredService<Microsoft.EntityFrameworkCore.Migrations.IMigrationsAssembly>().ModelSnapshot!;
        var designModel = sp.GetRequiredService<IModelRuntimeInitializer>().Initialize(snapshot.Model);
        var diffs = differ.GetDifferences(
            designModel.GetRelationalModel(),
            sp.GetRequiredService<Microsoft.EntityFrameworkCore.Metadata.IDesignTimeModel>().Model.GetRelationalModel());
        foreach (var d in diffs)
        {
            Console.Error.WriteLine($"DIFF: {d.GetType().Name} - {System.Text.Json.JsonSerializer.Serialize(d, d.GetType())}");
        }
    }
    Assert(!hasPending, "ApplicationDbContext has pending model changes vs ApplicationDbContextModelSnapshot.");

    var productEntity = db.Model.FindEntityType(typeof(Product));
    var variantEntity = db.Model.FindEntityType(typeof(ProductVariant));
    var attrEntity = db.Model.FindEntityType(typeof(CatalogAttribute));
    var attrValEntity = db.Model.FindEntityType(typeof(AttributeValue));
    var vavEntity = db.Model.FindEntityType(typeof(VariantAttributeValue));
    var serialEntity = db.Model.FindEntityType(typeof(VariantSerial));

    Assert(productEntity is not null, "Product entity should be mapped.");
    Assert(variantEntity is not null, "ProductVariant entity should be mapped.");
    Assert(attrEntity is not null, "CatalogAttribute entity should be mapped.");
    Assert(attrValEntity is not null, "AttributeValue entity should be mapped.");
    Assert(vavEntity is not null, "VariantAttributeValue entity should be mapped.");
    Assert(serialEntity is not null, "VariantSerial entity should be mapped.");

    Assert(productEntity?.GetDeclaredQueryFilters().Count > 0, "Product should have global CompanyId query filter.");
    Assert(variantEntity?.GetDeclaredQueryFilters().Count > 0, "ProductVariant should have global CompanyId query filter.");
    Assert(attrEntity?.GetDeclaredQueryFilters().Count > 0, "CatalogAttribute should have global CompanyId query filter.");
    Assert(attrValEntity?.GetDeclaredQueryFilters().Count > 0, "AttributeValue should have global CompanyId query filter.");
    Assert(vavEntity?.GetDeclaredQueryFilters().Count > 0, "VariantAttributeValue should have global CompanyId query filter.");
    Assert(serialEntity?.GetDeclaredQueryFilters().Count > 0, "VariantSerial should have global CompanyId query filter.");
}

// 2. Verify TenantContext drives CurrentCompanyId
var tenantCtx = new TenantContext();
tenantCtx.SetTenant(new TenantInfo(42, "Demo Shop", "demo-shop", null, "Host=localhost;Database=d", "Standard", true));
using (var tenantDb = new ApplicationDbContext(npgsqlOptions, tenantCtx))
{
    Assert(tenantDb.CurrentCompanyId == 42, $"Expected CurrentCompanyId 42, got {tenantDb.CurrentCompanyId}.");
}

// 3. Verify Grouping Preview rules (never auto-merges doubtful names)
var svc = new VariantMigrationService();
var sampleItems = new List<ProductItem>
{
    new() { Id = 10, Name = "Cotton Shirt - M", Sku = "COT-M", CategoryId = 1, ProductTypeId = 1 },
    new() { Id = 11, Name = "Cotton Shirt - L", Sku = "COT-L", CategoryId = 1, ProductTypeId = 1 },
    new() { Id = 12, Name = "Solo Item - XL", Sku = "SOLO-XL", CategoryId = 1, ProductTypeId = 1 },
    new() { Id = 13, Name = "Ambiguous - Blue - M", Sku = "AMB-1", CategoryId = 1, ProductTypeId = 1 },
    new() { Id = 14, Name = "Plain Towel", Sku = "TOW-1", CategoryId = 2, ProductTypeId = 2 },
};

var preview = svc.PreviewGrouping(sampleItems);
Assert(preview.AutoGroups.Count == 1, $"Expected 1 auto group, got {preview.AutoGroups.Count}.");
Assert(preview.AutoGroups[0].ProposedProductName == "Cotton Shirt", "Expected Cotton Shirt auto group.");
Assert(preview.AutoGroups[0].Items.Count == 2, "Expected 2 variants in Cotton Shirt group.");
Assert(preview.NeedsReview.Count == 2, $"Expected 2 needs-review items, got {preview.NeedsReview.Count}.");
Assert(preview.Standalone.Count == 1 && preview.Standalone[0].ProductItemId == 14, "Expected Plain Towel as standalone.");

// 4. Verify SaleItem snapshot ItemName takes precedence in SaleMapping
var snapItem = new SaleItem
{
    Id = 1,
    ProductBatchId = 1,
    ItemName = "Cotton Shirt - M (Sale Snapshot)",
    Quantity = 2,
    UnitPrice = 500m,
    GstRate = 5m,
    ProductBatch = new ProductBatch
    {
        Id = 1,
        BatchNumber = "B-1",
        ProductItem = new ProductItem { Id = 10, Name = "Cotton Shirt - M (Renamed)" }
    }
};
var snapDto = StoreSuiteSM.Application.Mapping.SaleMapping.ToDto(snapItem);
Assert(snapDto.ProductItemName == "Cotton Shirt - M (Sale Snapshot)", "SaleMapping must preserve snapshotted ItemName.");

if (failures.Count > 0)
{
    foreach (var f in failures) Console.Error.WriteLine($"FAIL: {f}");
    return 1;
}

Console.WriteLine("PASS: VariantMigrationChecks passed (0 pending model changes, query filters, grouping preview).");
return 0;
