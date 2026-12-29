using System;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Platform.Delegations;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.RoleAssignments;
using Cohesio.IAM.Domain.Platform.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence.Configurations;

internal sealed class PlatformRoleAssignmentConfiguration : IEntityTypeConfiguration<PlatformRoleAssignment>
{
    public void Configure(EntityTypeBuilder<PlatformRoleAssignment> builder)
    {
        builder.ToTable("platform_role_assignments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new PlatformRoleAssignmentId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.OperatorId)
            .HasConversion(id => id.Value, value => new PlatformOperatorId(value))
            .IsRequired();

        builder.Property(x => x.RoleId)
            .HasConversion(id => id.Value, value => new PlatformRoleId(value))
            .IsRequired();

        builder.OwnsOne(x => x.Scope, scope =>
        {
            scope.Property(s => s.ScopeType)
                .HasColumnName("scope_type")
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();

            scope.Property(s => s.ScopeId)
                .HasColumnName("scope_id");
        });

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.AssignedByOperatorId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new PlatformOperatorId(value.Value) : null);

        builder.Property(x => x.DelegationId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new PlatformAuthorizationDelegationId(value.Value) : null);

        builder.Property(x => x.AssignedAtUtc).IsRequired();
        builder.Property(x => x.EffectiveFromUtc).IsRequired();
        builder.Property(x => x.EffectiveUntilUtc);
        builder.Property(x => x.RevokedAtUtc);

        builder.Property(x => x.RevokedByOperatorId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new PlatformOperatorId(value.Value) : null);

        builder.Property(x => x.RevocationReason)
            .HasMaxLength(500);

        builder.ConfigureAuditMetadata<PlatformRoleAssignment, PlatformRoleAssignmentId>();

        builder.HasIndex(x => new { x.OperatorId, x.Status });
        builder.HasIndex(x => x.RoleId);
    }
}
