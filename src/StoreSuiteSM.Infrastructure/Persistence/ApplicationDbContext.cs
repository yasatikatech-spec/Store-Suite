using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using StoreSuiteSM.Domain.Entities;
using StoreSuiteSM.Infrastructure.Identity;

namespace StoreSuiteSM.Infrastructure.Persistence;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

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
}
