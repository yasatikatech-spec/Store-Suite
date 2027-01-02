using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class ProductTypeConfiguration : IEntityTypeConfiguration<ProductType>
{
    public void Configure(EntityTypeBuilder<ProductType> builder)
    {
        builder.ToTable("ProductTypes");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.Unit)
            .IsRequired()
            .HasMaxLength(30)
            .HasDefaultValue("Piece");

        builder.Property(t => t.TracksStock)
            .HasDefaultValue(true);

        builder.HasIndex(t => t.Name).IsUnique();

        builder.HasMany(t => t.Attributes)
            .WithOne(a => a.ProductType)
            .HasForeignKey(a => a.ProductTypeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProductTypeAttributeConfiguration : IEntityTypeConfiguration<ProductTypeAttribute>
{
    public void Configure(EntityTypeBuilder<ProductTypeAttribute> builder)
    {
        builder.ToTable("ProductTypeAttributes");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.DefaultValue)
            .HasMaxLength(200);

        builder.HasOne(a => a.Attribute)
            .WithMany(attr => attr.ProductTypeLinks)
            .HasForeignKey(a => a.AttributeId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class ProductItemAttributeValueConfiguration : IEntityTypeConfiguration<ProductItemAttributeValue>
{
    public void Configure(EntityTypeBuilder<ProductItemAttributeValue> builder)
    {
        builder.ToTable("ProductItemAttributeValues");

        builder.HasKey(v => v.Id);

        builder.Property(v => v.Value)
            .HasMaxLength(200);

        builder.HasOne(v => v.ProductItem)
            .WithMany(p => p.AttributeValues)
            .HasForeignKey(v => v.ProductItemId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(v => v.ProductTypeAttribute)
            .WithMany()
            .HasForeignKey(v => v.ProductTypeAttributeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
