using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class PurchaseReturnConfiguration : IEntityTypeConfiguration<PurchaseReturn>
{
    public void Configure(EntityTypeBuilder<PurchaseReturn> builder)
    {
        builder.ToTable("PurchaseReturns");
        builder.Property(r => r.Reason).IsRequired().HasMaxLength(500);
        builder.HasIndex(r => r.RequestId).IsUnique();
        builder.HasOne(r => r.PurchaseOrder).WithMany(o => o.Returns)
            .HasForeignKey(r => r.PurchaseOrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(r => r.Items).WithOne(i => i.PurchaseReturn)
            .HasForeignKey(i => i.PurchaseReturnId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class PurchaseReturnItemConfiguration : IEntityTypeConfiguration<PurchaseReturnItem>
{
    public void Configure(EntityTypeBuilder<PurchaseReturnItem> builder)
    {
        builder.ToTable("PurchaseReturnItems");
        builder.Property(i => i.UnitCost).HasPrecision(18, 2);
        builder.Property(i => i.ProductName).IsRequired().HasMaxLength(200);
        builder.Property(i => i.Sku).IsRequired().HasMaxLength(100);
        builder.HasIndex(i => new { i.PurchaseReturnId, i.PurchaseOrderItemId }).IsUnique();
        builder.HasOne(i => i.PurchaseOrderItem).WithMany().HasForeignKey(i => i.PurchaseOrderItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
