using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Configurations;

internal sealed class TenantMembershipConfiguration : IEntityTypeConfiguration<TenantMembership>
{
    public void Configure(EntityTypeBuilder<TenantMembership> builder)
    {
        builder.ToTable("memberships");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new TenantMembershipId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.TenantAccountId)
            .HasConversion(id => id.Value, value => new TenantAccountId(value))
            .IsRequired();

        builder.Property(x => x.TenantId).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.JoinedAtUtc);
        builder.Property(x => x.SuspendedAtUtc);
        builder.Property(x => x.RevokedAtUtc);
        builder.Property(x => x.RevocationReason).HasMaxLength(500);
        builder.Property(x => x.Version).IsConcurrencyToken().IsRequired();

        builder.ConfigureAuditMetadata<TenantMembership, TenantMembershipId>();

        builder.HasIndex(x => new { x.TenantAccountId, x.TenantId });
        builder.HasIndex(x => new { x.TenantId, x.Status });
    }
}
