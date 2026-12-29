using System;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Platform.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence.Configurations;

internal sealed class PlatformRoleConfiguration : IEntityTypeConfiguration<PlatformRole>
{
    public void Configure(EntityTypeBuilder<PlatformRole> builder)
    {
        builder.ToTable("platform_roles");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new PlatformRoleId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.Code)
            .HasConversion(code => code.Value, value => new PlatformRoleCode(value))
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Name)
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.IsSystemDefined)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.Version)
            .IsConcurrencyToken()
            .IsRequired();

        builder.ConfigureAuditMetadata<PlatformRole, PlatformRoleId>();

        builder.OwnsMany(x => x.Permissions, rp =>
        {
            rp.ToTable("platform_role_permissions");

            rp.WithOwner().HasForeignKey(p => p.RoleId);

            rp.HasKey(p => new { p.RoleId, p.PermissionId });

            rp.Property(p => p.RoleId)
                .HasConversion(id => id.Value, value => new PlatformRoleId(value))
                .ValueGeneratedNever();

            rp.Property(p => p.PermissionId)
                .HasConversion(id => id.Value, value => new PlatformPermissionId(value))
                .ValueGeneratedNever();

            rp.Property(p => p.AssignedAtUtc)
                .IsRequired();

            rp.Property(p => p.AssignedByOperatorId)
                .HasConversion(
                    id => id.HasValue ? id.Value.Value : (Guid?)null,
                    value => value.HasValue ? new PlatformOperatorId(value.Value) : null);
        });

        builder.Navigation(x => x.Permissions)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => x.Code)
            .IsUnique();
    }
}
