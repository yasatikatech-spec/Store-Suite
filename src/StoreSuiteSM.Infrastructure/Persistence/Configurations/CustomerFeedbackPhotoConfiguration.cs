using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class CustomerFeedbackPhotoConfiguration : IEntityTypeConfiguration<CustomerFeedbackPhoto>
{
    public void Configure(EntityTypeBuilder<CustomerFeedbackPhoto> builder)
    {
        builder.ToTable("CustomerFeedbackPhotos");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.ImageUrl)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(p => p.IsFeatured).HasDefaultValue(false);
    }
}
