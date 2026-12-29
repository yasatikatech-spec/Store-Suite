using Microsoft.EntityFrameworkCore;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence;

public class MasterDbContext : DbContext
{
    public MasterDbContext(DbContextOptions<MasterDbContext> options) : base(options)
    {
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<SuperAdminAccount> SuperAdminAccounts => Set<SuperAdminAccount>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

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
