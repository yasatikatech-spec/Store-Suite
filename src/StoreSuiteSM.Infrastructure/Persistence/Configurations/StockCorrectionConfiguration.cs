using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class StockCorrectionConfiguration : IEntityTypeConfiguration<StockCorrection>
{
    public void Configure(EntityTypeBuilder<StockCorrection> builder)
    {
        builder.ToTable("StockCorrections");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Reason).IsRequired().HasMaxLength(300);

        builder.HasOne(c => c.ProductBatch)
            .WithMany()
            .HasForeignKey(c => c.ProductBatchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
