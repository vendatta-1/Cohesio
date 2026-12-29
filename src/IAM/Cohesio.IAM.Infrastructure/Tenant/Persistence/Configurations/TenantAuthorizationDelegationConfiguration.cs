using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Tenant.Delegations;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Configurations;

internal sealed class TenantAuthorizationDelegationConfiguration : IEntityTypeConfiguration<TenantAuthorizationDelegation>
{
    public void Configure(EntityTypeBuilder<TenantAuthorizationDelegation> builder)
    {
        builder.ToTable("authorization_delegations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new TenantAuthorizationDelegationId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.TenantId).IsRequired();

        builder.Property(x => x.GrantingMembershipId)
            .HasConversion(id => id.Value, value => new TenantMembershipId(value))
            .IsRequired();

        builder.Property(x => x.DelegateMembershipId)
            .HasConversion(id => id.Value, value => new TenantMembershipId(value))
            .IsRequired();

        builder.Property(x => x.AllowedRoleId)
            .HasConversion(id => id.Value, value => new TenantRoleId(value))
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

        builder.ConfigureAuditMetadata<TenantAuthorizationDelegation, TenantAuthorizationDelegationId>();

        builder.HasIndex(x => new { x.TenantId, x.DelegateMembershipId, x.Status });
    }
}
