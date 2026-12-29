using System;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Tenant.Delegations;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.RoleAssignments;
using Cohesio.IAM.Domain.Tenant.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Configurations;

internal sealed class TenantRoleAssignmentConfiguration : IEntityTypeConfiguration<TenantRoleAssignment>
{
    public void Configure(EntityTypeBuilder<TenantRoleAssignment> builder)
    {
        builder.ToTable("role_assignments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new TenantRoleAssignmentId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.TenantId).IsRequired();

        builder.Property(x => x.MembershipId)
            .HasConversion(id => id.Value, value => new TenantMembershipId(value))
            .IsRequired();

        builder.Property(x => x.RoleId)
            .HasConversion(id => id.Value, value => new TenantRoleId(value))
            .IsRequired();

        builder.OwnsOne(x => x.Scope, scope =>
        {
            scope.Property(s => s.ScopeType).HasColumnName("scope_type").HasConversion<string>().HasMaxLength(32).IsRequired();
            scope.Property(s => s.ScopeId).HasColumnName("scope_id").IsRequired();
        });

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();

        builder.Property(x => x.AssignedByMembershipId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new TenantMembershipId(value.Value) : null);

        builder.Property(x => x.DelegationId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new TenantAuthorizationDelegationId(value.Value) : null);

        builder.Property(x => x.AssignedAtUtc).IsRequired();
        builder.Property(x => x.EffectiveFromUtc).IsRequired();
        builder.Property(x => x.EffectiveUntilUtc);
        builder.Property(x => x.RevokedAtUtc);
        builder.Property(x => x.RevocationReason).HasMaxLength(500);

        builder.ConfigureAuditMetadata<TenantRoleAssignment, TenantRoleAssignmentId>();

        builder.HasIndex(x => new { x.TenantId, x.MembershipId, x.Status });
        builder.HasIndex(x => x.RoleId);
    }
}
