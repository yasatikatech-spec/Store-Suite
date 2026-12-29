using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class StoreSettingsConfiguration : IEntityTypeConfiguration<StoreSettings>
{
    public void Configure(EntityTypeBuilder<StoreSettings> builder)
    {
        builder.ToTable("StoreSettings");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.StoreName).HasMaxLength(120);
        builder.Property(s => s.StoreTagline).HasMaxLength(200);
        builder.Property(s => s.LogoUrl).HasMaxLength(500);
        builder.Property(s => s.WhatsAppBusinessNumber).HasMaxLength(20);
        builder.Property(s => s.MobileEditorialFirstEyebrow).HasMaxLength(60);
        builder.Property(s => s.MobileEditorialFirstTitle).HasMaxLength(80);
        builder.Property(s => s.MobileEditorialFirstButtonText).HasMaxLength(40);
        builder.Property(s => s.MobileEditorialFirstLink).HasMaxLength(300);
        builder.Property(s => s.MobileEditorialSecondEyebrow).HasMaxLength(60);
        builder.Property(s => s.MobileEditorialSecondTitle).HasMaxLength(80);
        builder.Property(s => s.MobileEditorialSecondButtonText).HasMaxLength(40);
        builder.Property(s => s.MobileEditorialSecondLink).HasMaxLength(300);
    }
}
