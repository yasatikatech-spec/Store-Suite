using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class ProductComboConfiguration : IEntityTypeConfiguration<ProductCombo>
{
    public void Configure(EntityTypeBuilder<ProductCombo> builder)
    {
        builder.ToTable("ProductCombos");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(c => c.Description)
            .HasMaxLength(1000);

        builder.Property(c => c.ComboPrice).HasPrecision(18, 2);

        builder.HasMany(c => c.Items)
            .WithOne(i => i.Combo)
            .HasForeignKey(i => i.ComboId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProductComboItemConfiguration : IEntityTypeConfiguration<ProductComboItem>
{
    public void Configure(EntityTypeBuilder<ProductComboItem> builder)
    {
        builder.ToTable("ProductComboItems");

        builder.HasKey(i => i.Id);

        builder.HasOne(i => i.ProductItem)
            .WithMany()
            .HasForeignKey(i => i.ProductItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(i => i.Alternatives)
            .WithOne(a => a.ComboItem)
            .HasForeignKey(a => a.ComboItemId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProductComboItemAlternativeConfiguration : IEntityTypeConfiguration<ProductComboItemAlternative>
{
    public void Configure(EntityTypeBuilder<ProductComboItemAlternative> builder)
    {
        builder.ToTable("ProductComboItemAlternatives");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.PriceAdjustment).HasPrecision(18, 2);

        builder.HasOne(a => a.ProductItem)
            .WithMany()
            .HasForeignKey(a => a.ProductItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
