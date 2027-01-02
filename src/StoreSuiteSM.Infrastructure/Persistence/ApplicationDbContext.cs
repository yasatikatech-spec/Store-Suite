using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using StoreSuiteSM.Application.Interfaces;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Infrastructure.Identity;

namespace StoreSuiteSM.Infrastructure.Persistence;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    private readonly ITenantContext? _tenantContext;

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options,
        ITenantContext? tenantContext = null) : base(options)
    {
        _tenantContext = tenantContext;
    }

    public int CurrentCompanyId => _tenantContext?.CurrentTenant?.Id ?? 0;

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ProductItem> ProductItems => Set<ProductItem>();
    public DbSet<ProductBatch> ProductBatches => Set<ProductBatch>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderItem> PurchaseOrderItems => Set<PurchaseOrderItem>();
    public DbSet<PurchaseOrderPartner> PurchaseOrderPartners => Set<PurchaseOrderPartner>();
    public DbSet<PurchaseReturn> PurchaseReturns => Set<PurchaseReturn>();
    public DbSet<PurchaseReturnItem> PurchaseReturnItems => Set<PurchaseReturnItem>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleItem> SaleItems => Set<SaleItem>();
    public DbSet<SaleReturn> SaleReturns => Set<SaleReturn>();
    public DbSet<SaleReturnItem> SaleReturnItems => Set<SaleReturnItem>();
    public DbSet<Partner> Partners => Set<Partner>();
    public DbSet<ProductType> ProductTypes => Set<ProductType>();
    public DbSet<ProductTypeAttribute> ProductTypeAttributes => Set<ProductTypeAttribute>();
    public DbSet<ProductItemAttributeValue> ProductItemAttributeValues => Set<ProductItemAttributeValue>();
    public DbSet<CatalogAttribute> Attributes => Set<CatalogAttribute>();
    public DbSet<AttributeValue> AttributeValues => Set<AttributeValue>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<VariantAttributeValue> VariantAttributeValues => Set<VariantAttributeValue>();
    public DbSet<VariantSerial> VariantSerials => Set<VariantSerial>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<OnlineOrder> OnlineOrders => Set<OnlineOrder>();
    public DbSet<OnlineOrderItem> OnlineOrderItems => Set<OnlineOrderItem>();
    public DbSet<StoreSettings> StoreSettings => Set<StoreSettings>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<PartnerWithdrawal> PartnerWithdrawals => Set<PartnerWithdrawal>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
    public DbSet<PartnerSettlement> PartnerSettlements => Set<PartnerSettlement>();
    public DbSet<Banner> Banners => Set<Banner>();
    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();
    public DbSet<CustomerFeedbackPhoto> CustomerFeedbackPhotos => Set<CustomerFeedbackPhoto>();
    public DbSet<StockNotificationRequest> StockNotificationRequests => Set<StockNotificationRequest>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<ProductCombo> ProductCombos => Set<ProductCombo>();
    public DbSet<ProductComboItem> ProductComboItems => Set<ProductComboItem>();
    public DbSet<StockCorrection> StockCorrections => Set<StockCorrection>();
    public DbSet<BankTransaction> BankTransactions => Set<BankTransaction>();
    public DbSet<DailyClosing> DailyClosings => Set<DailyClosing>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        modelBuilder.Entity<CatalogAttribute>().HasQueryFilter(e => CurrentCompanyId == 0 || e.CompanyId == CurrentCompanyId);
        modelBuilder.Entity<AttributeValue>().HasQueryFilter(e => CurrentCompanyId == 0 || e.CompanyId == CurrentCompanyId);
        modelBuilder.Entity<Product>().HasQueryFilter(e => CurrentCompanyId == 0 || e.CompanyId == CurrentCompanyId);
        modelBuilder.Entity<ProductVariant>().HasQueryFilter(e => CurrentCompanyId == 0 || e.CompanyId == CurrentCompanyId);
        modelBuilder.Entity<VariantAttributeValue>().HasQueryFilter(e => CurrentCompanyId == 0 || e.CompanyId == CurrentCompanyId);
        modelBuilder.Entity<VariantSerial>().HasQueryFilter(e => CurrentCompanyId == 0 || e.CompanyId == CurrentCompanyId);

        // Npgsql requires DateTime.Kind == Utc for "timestamp with time zone" columns.
        // Form-bound dates arrive with Kind=Unspecified, so normalize every DateTime property here
        // rather than requiring every caller to remember to do it.
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        var utcNullableConverter = new ValueConverter<DateTime?, DateTime?>(
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v,
            v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                {
                    property.SetValueConverter(utcConverter);
                }
                else if (property.ClrType == typeof(DateTime?))
                {
                    property.SetValueConverter(utcNullableConverter);
                }
            }
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampCompanyId();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampCompanyId();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void StampCompanyId()
    {
        if (CurrentCompanyId <= 0) return;
        foreach (var entry in ChangeTracker.Entries<ICompanyScoped>())
        {
            if (entry.State == EntityState.Added && entry.Entity.CompanyId == 0)
            {
                entry.Entity.CompanyId = CurrentCompanyId;
            }
        }
    }
}
