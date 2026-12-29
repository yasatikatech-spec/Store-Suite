using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Domain.Entities;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class BankTransactionConfiguration : IEntityTypeConfiguration<BankTransaction>
{
    public void Configure(EntityTypeBuilder<BankTransaction> builder)
    {
        builder.ToTable("BankTransactions");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.Amount)
            .HasPrecision(18, 2);

        builder.Property(b => b.Description)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(b => b.Reference)
            .HasMaxLength(150);

        builder.HasIndex(b => b.TransactionDate);
    }
}
