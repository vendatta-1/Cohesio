using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Domain.Tenant.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Configurations;

internal sealed class TenantRoleConfiguration : IEntityTypeConfiguration<TenantRole>
{
    public void Configure(EntityTypeBuilder<TenantRole> builder)
    {
        builder.ToTable("roles");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new TenantRoleId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.TenantId);

        builder.Property(x => x.Code)
            .HasConversion(code => code.Value, value => new TenantRoleCode(value))
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Origin).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.Version).IsConcurrencyToken().IsRequired();

        builder.ConfigureAuditMetadata<TenantRole, TenantRoleId>();

        builder.OwnsMany(x => x.Permissions, rp =>
        {
            rp.ToTable("role_permissions");
            rp.WithOwner().HasForeignKey(p => p.RoleId);
            rp.HasKey(p => new { p.RoleId, p.PermissionId });

            rp.Property(p => p.RoleId)
                .HasConversion(id => id.Value, value => new TenantRoleId(value))
                .ValueGeneratedNever();

            rp.Property(p => p.PermissionId)
                .HasConversion(id => id.Value, value => new TenantPermissionId(value))
                .ValueGeneratedNever();

            rp.Property(p => p.AssignedAtUtc).IsRequired();
        });

        builder.Navigation(x => x.Permissions).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
    }
}
