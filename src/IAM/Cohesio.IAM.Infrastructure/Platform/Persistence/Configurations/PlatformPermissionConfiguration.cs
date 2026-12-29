using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Platform.Permissions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence.Configurations;

internal sealed class PlatformPermissionConfiguration : IEntityTypeConfiguration<PlatformPermission>
{
    public void Configure(EntityTypeBuilder<PlatformPermission> builder)
    {
        builder.ToTable("platform_permissions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new PlatformPermissionId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.Code)
            .HasConversion(code => code.Value, value => new PlatformPermissionCode(value))
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.Resource)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.RiskLevel)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.ConfigureAuditMetadata<PlatformPermission, PlatformPermissionId>();

        builder.HasIndex(x => x.Code)
            .IsUnique();
    }
}
