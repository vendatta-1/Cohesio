using System;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Platform.Delegations;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence.Configurations;

internal sealed class PlatformAuthorizationDelegationConfiguration : IEntityTypeConfiguration<PlatformAuthorizationDelegation>
{
    public void Configure(EntityTypeBuilder<PlatformAuthorizationDelegation> builder)
    {
        builder.ToTable("platform_authorization_delegations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new PlatformAuthorizationDelegationId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.DelegatorOperatorId)
            .HasConversion(id => id.Value, value => new PlatformOperatorId(value))
            .IsRequired();

        builder.Property(x => x.DelegateOperatorId)
            .HasConversion(id => id.Value, value => new PlatformOperatorId(value))
            .IsRequired();

        builder.Property(x => x.AllowedRoleId)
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

        builder.Property(x => x.EffectiveFromUtc).IsRequired();
        builder.Property(x => x.EffectiveUntilUtc);
        builder.Property(x => x.RevokedAtUtc);

        builder.Property(x => x.RevokedByOperatorId)
            .HasConversion(
                id => id.HasValue ? id.Value.Value : (Guid?)null,
                value => value.HasValue ? new PlatformOperatorId(value.Value) : null);

        builder.Property(x => x.RevocationReason)
            .HasMaxLength(500);

        builder.ConfigureAuditMetadata<PlatformAuthorizationDelegation, PlatformAuthorizationDelegationId>();

        builder.HasIndex(x => new { x.DelegateOperatorId, x.Status });
        builder.HasIndex(x => x.DelegatorOperatorId);
    }
}
