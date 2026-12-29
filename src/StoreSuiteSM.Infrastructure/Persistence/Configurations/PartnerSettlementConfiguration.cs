using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class PartnerSettlementConfiguration : IEntityTypeConfiguration<PartnerSettlement>
{
    public void Configure(EntityTypeBuilder<PartnerSettlement> builder)
    {
        builder.ToTable("PartnerSettlements");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Amount).HasPrecision(18, 2);
        builder.Property(s => s.Note).HasMaxLength(500);

        builder.HasOne(s => s.OwedByPartner)
            .WithMany()
            .HasForeignKey(s => s.OwedByPartnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.OwedToPartner)
            .WithMany()
            .HasForeignKey(s => s.OwedToPartnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Expense)
            .WithMany()
            .HasForeignKey(s => s.ExpenseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
