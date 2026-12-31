using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Domain.Academy.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Configurations;

/// <summary>EF Core mapping configuration for <see cref="AcademyRole"/> and its owned <see cref="AcademyRolePermission"/> rows.</summary>
internal sealed class AcademyRoleConfiguration : IEntityTypeConfiguration<AcademyRole>
{
    /// <summary>Configures role columns, owned role-permission join table, and unique role code index.</summary>
    public void Configure(EntityTypeBuilder<AcademyRole> builder)
    {
        builder.ToTable("roles");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new AcademyRoleId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.AcademyId).IsRequired();

        builder.Property(x => x.Code)
            .HasConversion(code => code.Value, value => new AcademyRoleCode(value))
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.IsSystemRole).IsRequired();
        builder.Property(x => x.IsProtected).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken().IsRequired();

        builder.ConfigureAuditMetadata<AcademyRole, AcademyRoleId>();

        builder.OwnsMany(x => x.Permissions, rp =>
        {
            rp.ToTable("role_permissions");
            rp.WithOwner().HasForeignKey(p => p.AcademyRoleId);
            rp.HasKey(p => new { p.AcademyRoleId, p.AcademyPermissionId });

            rp.Property(p => p.AcademyRoleId)
                .HasConversion(id => id.Value, value => new AcademyRoleId(value))
                .ValueGeneratedNever();

            rp.Property(p => p.AcademyPermissionId)
                .HasConversion(id => id.Value, value => new AcademyPermissionId(value))
                .ValueGeneratedNever();

            rp.Property(p => p.CreatedAtUtc).IsRequired();
        });

        builder.Navigation(x => x.Permissions).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new { x.AcademyId, x.Code }).IsUnique();
    }
}
