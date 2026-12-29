using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StoreSuiteSM.Infrastructure.Identity;

namespace StoreSuiteSM.Infrastructure.Persistence.Configurations;

public class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("RolePermissions");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.ModuleKey)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(p => new { p.RoleId, p.ModuleKey }).IsUnique();

        builder.HasOne<IdentityRole>()
            .WithMany()
            .HasForeignKey(p => p.RoleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
