using Cohesio.IAM.Infrastructure.Platform.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence.Configurations;

/// <summary>
/// EF Core entity configuration for <see cref="PlatformMfaChallenge"/> inside <c>platform_iam.mfa_challenges</c>.
/// </summary>
internal sealed class PlatformMfaChallengeConfiguration : IEntityTypeConfiguration<PlatformMfaChallenge>
{
    public void Configure(EntityTypeBuilder<PlatformMfaChallenge> builder)
    {
        builder.ToTable("mfa_challenges", PlatformIamDbContext.Schema);
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ChallengeTokenHash).IsRequired().HasMaxLength(128);
        builder.HasIndex(x => x.ChallengeTokenHash).IsUnique();
        builder.HasIndex(x => x.PlatformOperatorId);
    }
}
