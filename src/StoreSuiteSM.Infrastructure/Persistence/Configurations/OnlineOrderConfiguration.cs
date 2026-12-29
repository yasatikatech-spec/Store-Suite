using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class OnlineOrderConfiguration : IEntityTypeConfiguration<OnlineOrder>
{
    public void Configure(EntityTypeBuilder<OnlineOrder> builder)
    {
        builder.ToTable("OnlineOrders");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.CustomerName).IsRequired().HasMaxLength(200);
        builder.Property(o => o.CustomerPhone).IsRequired().HasMaxLength(20);
        builder.Property(o => o.CustomerAddress).IsRequired().HasMaxLength(500);

        builder.Property(o => o.ComboName).HasMaxLength(200);
        builder.Property(o => o.ComboPrice).HasPrecision(18, 2);

        builder.Property(o => o.CouponCode).HasMaxLength(30);
        builder.Property(o => o.DiscountAmount).HasPrecision(18, 2);

        builder.Ignore(o => o.TotalAmount);

        builder.HasMany(o => o.Items)
            .WithOne(i => i.OnlineOrder)
            .HasForeignKey(i => i.OnlineOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // SetNull (not Restrict/Cascade) - ComboName/ComboPrice are snapshots that make this order
        // stand on its own, so deleting the combo later should neither be blocked by old orders
        // nor wipe their history, just drop the now-meaningless back-reference.
        builder.HasOne<ProductCombo>()
            .WithMany()
            .HasForeignKey(o => o.ProductComboId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class OnlineOrderItemConfiguration : IEntityTypeConfiguration<OnlineOrderItem>
{
    public void Configure(EntityTypeBuilder<OnlineOrderItem> builder)
    {
        builder.ToTable("OnlineOrderItems");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.ProductName).IsRequired().HasMaxLength(200);
        builder.Property(i => i.UnitPrice).HasPrecision(18, 2);

        builder.HasOne(i => i.ProductItem)
            .WithMany()
            .HasForeignKey(i => i.ProductItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(i => i.LineTotal);
    }
}
