using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class SaleEstimationConfiguration : IEntityTypeConfiguration<SaleEstimation>
{
    public void Configure(EntityTypeBuilder<SaleEstimation> builder)
    {
        builder.ToTable("SaleEstimations");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.EstimateNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(s => s.EstimateNumber).IsUnique();

        builder.Property(s => s.CustomerName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(s => s.DeliveryCharge).HasPrecision(18, 2);

        builder.Ignore(s => s.TotalAmount);
        builder.Ignore(s => s.RoundOffAmount);
        builder.Ignore(s => s.GrandTotal);

        builder.HasMany(s => s.Items)
            .WithOne(i => i.Estimation)
            .HasForeignKey(i => i.EstimationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(s => s.ConvertedSale)
            .WithMany()
            .HasForeignKey(s => s.ConvertedSaleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SaleEstimationItemConfiguration : IEntityTypeConfiguration<SaleEstimationItem>
{
    public void Configure(EntityTypeBuilder<SaleEstimationItem> builder)
    {
        builder.ToTable("SaleEstimationItems");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.UnitPrice).HasPrecision(18, 2);
        builder.Property(i => i.Discount).HasPrecision(18, 2);

        builder.HasOne(i => i.ProductBatch)
            .WithMany()
            .HasForeignKey(i => i.ProductBatchId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(i => i.LineTotal);
    }
}
