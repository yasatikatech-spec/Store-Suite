using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class StockNotificationRequestConfiguration : IEntityTypeConfiguration<StockNotificationRequest>
{
    public void Configure(EntityTypeBuilder<StockNotificationRequest> builder)
    {
        builder.ToTable("StockNotificationRequests");

        builder.HasKey(r => r.Id);

        builder.Property(r => r.ContactValue)
            .IsRequired()
            .HasMaxLength(30);

        builder.HasOne(r => r.ProductItem)
            .WithMany()
            .HasForeignKey(r => r.ProductItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
