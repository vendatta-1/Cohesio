using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Academy.Delegations;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Configurations;

/// <summary>EF Core mapping configuration for <see cref="AcademyAuthorizationDelegation"/> aggregates.</summary>
internal sealed class AcademyAuthorizationDelegationConfiguration : IEntityTypeConfiguration<AcademyAuthorizationDelegation>
{
    /// <summary>Configures delegation keys, owned Academy/Branch/Resource scope columns, and lookup indexes.</summary>
    public void Configure(EntityTypeBuilder<AcademyAuthorizationDelegation> builder)
    {
        builder.ToTable("authorization_delegations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new AcademyAuthorizationDelegationId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.AcademyId).IsRequired();

        builder.Property(x => x.DelegatorMembershipId)
            .HasConversion(id => id.Value, value => new AcademyMembershipId(value))
            .IsRequired();

        builder.Property(x => x.DelegateMembershipId)
            .HasConversion(id => id.Value, value => new AcademyMembershipId(value))
            .IsRequired();

        builder.Property(x => x.AllowedRoleId)
            .HasConversion(id => id.Value, value => new AcademyRoleId(value))
            .IsRequired();

        builder.OwnsOne(x => x.Scope, scope =>
        {
            scope.Property(s => s.ScopeType).HasColumnName("scope_type").HasConversion<string>().HasMaxLength(32).IsRequired();
            scope.Property(s => s.ScopeId).HasColumnName("scope_id").IsRequired();
        });

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.EffectiveFromUtc).IsRequired();
        builder.Property(x => x.EffectiveUntilUtc);
        builder.Property(x => x.RevokedAtUtc);
        builder.Property(x => x.RevocationReason).HasMaxLength(500);
        builder.Property(x => x.Version).IsConcurrencyToken().IsRequired();

        builder.ConfigureAuditMetadata<AcademyAuthorizationDelegation, AcademyAuthorizationDelegationId>();

        builder.HasIndex(x => new { x.AcademyId, x.DelegateMembershipId, x.Status });
    }
}
