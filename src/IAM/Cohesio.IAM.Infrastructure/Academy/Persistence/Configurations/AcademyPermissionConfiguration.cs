using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Academy.Permissions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Configurations;

/// <summary>EF Core mapping configuration for registered <see cref="AcademyPermission"/> definitions.</summary>
internal sealed class AcademyPermissionConfiguration : IEntityTypeConfiguration<AcademyPermission>
{
    /// <summary>Configures primary key, unique permission code index, and audit metadata.</summary>
    public void Configure(EntityTypeBuilder<AcademyPermission> builder)
    {
        builder.ToTable("permissions");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new AcademyPermissionId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.Code)
            .HasConversion(code => code.Value, value => new AcademyPermissionCode(value))
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Module).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();

        builder.ConfigureAuditMetadata<AcademyPermission, AcademyPermissionId>();

        builder.HasIndex(x => x.Code).IsUnique();
    }
}
