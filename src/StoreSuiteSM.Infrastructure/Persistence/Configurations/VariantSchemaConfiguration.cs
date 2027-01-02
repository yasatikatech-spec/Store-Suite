using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class CatalogAttributeConfiguration : IEntityTypeConfiguration<CatalogAttribute>
{
    public void Configure(EntityTypeBuilder<CatalogAttribute> builder)
    {
        builder.ToTable("Attributes");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Name).IsRequired().HasMaxLength(100);
        builder.HasIndex(a => new { a.CompanyId, a.Name }).IsUnique();

        builder.HasMany(a => a.Values)
            .WithOne(v => v.Attribute)
            .HasForeignKey(v => v.AttributeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class AttributeValueConfiguration : IEntityTypeConfiguration<AttributeValue>
{
    public void Configure(EntityTypeBuilder<AttributeValue> builder)
    {
        builder.ToTable("AttributeValues");
        builder.HasKey(v => v.Id);

        builder.Property(v => v.Value).IsRequired().HasMaxLength(200);
        builder.HasIndex(v => new { v.CompanyId, v.AttributeId, v.Value }).IsUnique();
    }
}

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
        builder.Property(p => p.Description).HasMaxLength(1000);
        builder.Property(p => p.GstRate).HasPrecision(18, 2);
        builder.Property(p => p.HsnCode).HasMaxLength(20);
        builder.HasIndex(p => new { p.CompanyId, p.Name });

        builder.HasOne(p => p.Category)
            .WithMany()
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.ProductType)
            .WithMany()
            .HasForeignKey(p => p.ProductTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Variants)
            .WithOne(v => v.Product)
            .HasForeignKey(v => v.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.ToTable("ProductVariants");
        builder.HasKey(v => v.Id);

        builder.Property(v => v.Sku).IsRequired().HasMaxLength(50);
        builder.Property(v => v.Barcode).HasMaxLength(100);
        builder.Property(v => v.VariantName).IsRequired().HasMaxLength(200);
        builder.Property(v => v.CostPrice).HasPrecision(18, 2);
        builder.Property(v => v.SellingPrice).HasPrecision(18, 2);
        builder.Property(v => v.StorefrontPrice).HasPrecision(18, 2);
        builder.Property(v => v.CompareAtPrice).HasPrecision(18, 2);

        builder.HasIndex(v => new { v.CompanyId, v.Sku }).IsUnique();
        builder.HasIndex(v => new { v.CompanyId, v.Barcode })
            .IsUnique()
            .HasFilter("\"Barcode\" IS NOT NULL");

        builder.HasMany(v => v.AttributeValues)
            .WithOne(av => av.ProductVariant)
            .HasForeignKey(av => av.ProductVariantId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(v => v.Serials)
            .WithOne(s => s.ProductVariant)
            .HasForeignKey(s => s.ProductVariantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class VariantAttributeValueConfiguration : IEntityTypeConfiguration<VariantAttributeValue>
{
    public void Configure(EntityTypeBuilder<VariantAttributeValue> builder)
    {
        builder.ToTable("VariantAttributeValues");
        builder.HasKey(v => v.Id);

        builder.Property(v => v.Value).IsRequired().HasMaxLength(200);
        builder.HasIndex(v => new { v.CompanyId, v.ProductVariantId, v.AttributeId }).IsUnique();

        builder.HasOne(v => v.Attribute)
            .WithMany()
            .HasForeignKey(v => v.AttributeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.AttributeValue)
            .WithMany()
            .HasForeignKey(v => v.AttributeValueId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class VariantSerialConfiguration : IEntityTypeConfiguration<VariantSerial>
{
    public void Configure(EntityTypeBuilder<VariantSerial> builder)
    {
        builder.ToTable("VariantSerials");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.SerialNumber).IsRequired().HasMaxLength(100);
        builder.HasIndex(s => new { s.CompanyId, s.SerialNumber }).IsUnique();

        builder.HasOne(s => s.ProductBatch)
            .WithMany()
            .HasForeignKey(s => s.ProductBatchId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(s => s.PurchaseOrderItem)
            .WithMany()
            .HasForeignKey(s => s.PurchaseOrderItemId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(s => s.SaleItem)
            .WithMany()
            .HasForeignKey(s => s.SaleItemId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
