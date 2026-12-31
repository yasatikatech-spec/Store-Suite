using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence;

public class MasterDbContext : DbContext
{
    public MasterDbContext(DbContextOptions<MasterDbContext> options) : base(options)
    {
    }

    public DbSet<BusinessType> BusinessTypes => Set<BusinessType>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<SuperAdminAccount> SuperAdminAccounts => Set<SuperAdminAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<BusinessType>(entity =>
        {
            entity.ToTable("business_types");
            entity.HasKey(b => b.Id);
            entity.Property(b => b.Code).HasMaxLength(50).IsRequired();
            entity.HasIndex(b => b.Code).IsUnique();
            entity.Property(b => b.Name).HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<SubscriptionPlan>(entity =>
        {
            entity.ToTable("subscription_plans");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Code).HasMaxLength(50).IsRequired();
            entity.HasIndex(p => p.Code).IsUnique();
            entity.Property(p => p.Name).HasMaxLength(100).IsRequired();
            entity.Property(p => p.Description).HasMaxLength(500);
            entity.Property(p => p.MonthlyPrice).HasPrecision(18, 2);
            entity.Property(p => p.EnabledModulesJson).IsRequired();
        });

        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.ToTable("tenants");
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Name).HasMaxLength(200).IsRequired();
            entity.Property(t => t.Slug).HasMaxLength(100).IsRequired();
            entity.HasIndex(t => t.Slug).IsUnique();
            entity.Property(t => t.CustomDomain).HasMaxLength(255);
            entity.Property(t => t.ConnectionString).IsRequired();
            entity.Property(t => t.PlanName).HasMaxLength(50).IsRequired();
            entity.Property(t => t.SubscriptionStatus).HasMaxLength(30).IsRequired();
            entity.HasOne(t => t.BusinessType)
                .WithMany()
                .HasForeignKey(t => t.BusinessTypeId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(t => t.SubscriptionPlan)
                .WithMany()
                .HasForeignKey(t => t.SubscriptionPlanId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SuperAdminAccount>(entity =>
        {
            entity.ToTable("super_admin_accounts");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Email).HasMaxLength(256).IsRequired();
            entity.HasIndex(s => s.Email).IsUnique();
            entity.Property(s => s.PasswordHash).IsRequired();
            entity.Property(s => s.DisplayName).HasMaxLength(150).IsRequired();
        });
    }
}
