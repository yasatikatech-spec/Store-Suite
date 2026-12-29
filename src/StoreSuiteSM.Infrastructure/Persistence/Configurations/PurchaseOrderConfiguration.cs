using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.ToTable("PurchaseOrders");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.OrderNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(o => o.OrderNumber).IsUnique();

        builder.Property(o => o.PurchaseInvoiceNumber)
            .HasMaxLength(100);

        builder.Property(o => o.SupplierName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(o => o.BalanceAmount).HasPrecision(18, 2);

        builder.Ignore(o => o.TotalAmount);

        builder.HasMany(o => o.Items)
            .WithOne(i => i.PurchaseOrder)
            .HasForeignKey(i => i.PurchaseOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(o => o.PartnerShares)
            .WithOne(ps => ps.PurchaseOrder)
            .HasForeignKey(ps => ps.PurchaseOrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class PurchaseOrderPartnerConfiguration : IEntityTypeConfiguration<PurchaseOrderPartner>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderPartner> builder)
    {
        builder.ToTable("PurchaseOrderPartners");

        builder.HasKey(ps => ps.Id);

        builder.Property(ps => ps.SharePercentage)
            .HasPrecision(5, 2);

        builder.Property(ps => ps.NewAmount)
            .HasPrecision(18, 2);

        builder.HasOne(ps => ps.Partner)
            .WithMany()
            .HasForeignKey(ps => ps.PartnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PurchaseOrderItemConfiguration : IEntityTypeConfiguration<PurchaseOrderItem>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderItem> builder)
    {
        builder.ToTable("PurchaseOrderItems");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.UnitCost).HasPrecision(18, 2);

        builder.HasOne(i => i.ProductItem)
            .WithMany(p => p.PurchaseOrderItems)
            .HasForeignKey(i => i.ProductItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(i => i.LineTotal);
    }
}
