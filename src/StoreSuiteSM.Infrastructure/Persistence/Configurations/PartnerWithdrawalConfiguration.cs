using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class PartnerWithdrawalConfiguration : IEntityTypeConfiguration<PartnerWithdrawal>
{
    public void Configure(EntityTypeBuilder<PartnerWithdrawal> builder)
    {
        builder.ToTable("PartnerWithdrawals");

        builder.HasKey(w => w.Id);

        builder.Property(w => w.Amount).HasPrecision(18, 2);

        builder.Property(w => w.Note).HasMaxLength(500);

        builder.HasOne(w => w.Partner)
            .WithMany()
            .HasForeignKey(w => w.PartnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
