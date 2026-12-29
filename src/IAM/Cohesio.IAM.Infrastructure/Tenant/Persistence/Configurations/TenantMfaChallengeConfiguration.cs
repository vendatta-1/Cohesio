using Cohesio.IAM.Infrastructure.Tenant.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Configurations;

/// <summary>
/// EF Core entity configuration for <see cref="TenantMfaChallenge"/> inside <c>tenant_iam.mfa_challenges</c>.
/// </summary>
internal sealed class TenantMfaChallengeConfiguration : IEntityTypeConfiguration<TenantMfaChallenge>
{
    public void Configure(EntityTypeBuilder<TenantMfaChallenge> builder)
    {
        builder.ToTable("mfa_challenges", TenantIamDbContext.Schema);
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ChallengeTokenHash).IsRequired().HasMaxLength(128);
        builder.HasIndex(x => x.ChallengeTokenHash).IsUnique();
        builder.HasIndex(x => x.TenantAccountId);
    }
}
