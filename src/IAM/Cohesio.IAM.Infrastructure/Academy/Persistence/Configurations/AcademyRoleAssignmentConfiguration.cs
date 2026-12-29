using System;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Academy.Delegations;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.RoleAssignments;
using Cohesio.IAM.Domain.Academy.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Configurations;

/// <summary>EF Core mapping configuration for scoped <see cref="AcademyRoleAssignment"/> aggregates (Academy/Branch/Resource).</summary>
internal sealed class AcademyRoleAssignmentConfiguration : IEntityTypeConfiguration<AcademyRoleAssignment>
{
    /// <summary>Configures strongly typed IDs, owned scope columns, effective period, concurrency token, and lookup indexes.</summary>
    public void Configure(EntityTypeBuilder<AcademyRoleAssignment> builder)
    {
        builder.ToTable("role_assignments");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new AcademyRoleAssignmentId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.AcademyId).IsRequired();

        builder.Property(x => x.MembershipId)
            .HasConversion(id => id.Value, value => new AcademyMembershipId(value))
            .IsRequired();

        builder.Property(x => x.RoleId)
            .HasConversion(id => id.Value, value => new AcademyRoleId(value))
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
                value => value.HasValue ? new AcademyMembershipId(value.Value) : null);

        builder.Property(x => x.DelegationId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new AcademyAuthorizationDelegationId(value.Value) : null);

        builder.Property(x => x.AssignedAtUtc).IsRequired();
        builder.Property(x => x.EffectiveFromUtc).IsRequired();
        builder.Property(x => x.EffectiveUntilUtc);
        builder.Property(x => x.RevokedAtUtc);
        builder.Property(x => x.RevocationReason).HasMaxLength(500);
        builder.Property(x => x.Version).IsConcurrencyToken().IsRequired();

        builder.ConfigureAuditMetadata<AcademyRoleAssignment, AcademyRoleAssignmentId>();

        builder.HasIndex(x => new { x.AcademyId, x.MembershipId, x.Status });
        builder.HasIndex(x => x.RoleId);
    }
}
