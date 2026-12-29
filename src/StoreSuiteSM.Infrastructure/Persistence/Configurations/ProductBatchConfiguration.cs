using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class ProductBatchConfiguration : IEntityTypeConfiguration<ProductBatch>
{
    public void Configure(EntityTypeBuilder<ProductBatch> builder)
    {
        builder.ToTable("ProductBatches");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.BatchNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(b => b.CostPrice).HasPrecision(18, 2);
        builder.Property(b => b.DeliveryCharge).HasPrecision(18, 2);
        builder.Property(b => b.OtherCharge).HasPrecision(18, 2);
        builder.Property(b => b.UnitPrice).HasPrecision(18, 2);

        builder.HasOne(b => b.ProductItem)
            .WithMany(p => p.Batches)
            .HasForeignKey(b => b.ProductItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.PurchaseOrderItem)
            .WithOne(i => i.Batch)
            .HasForeignKey<ProductBatch>(b => b.PurchaseOrderItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(b => b.PurchaseOrderItemId).IsUnique();
    }
}
