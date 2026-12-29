using Cohesio.IAM.Infrastructure.Academy.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Configurations;

/// <summary>
/// EF Core entity configuration for <see cref="AcademyMfaChallenge"/> inside <c>academy_iam.mfa_challenges</c>.
/// </summary>
internal sealed class AcademyMfaChallengeConfiguration : IEntityTypeConfiguration<AcademyMfaChallenge>
{
    public void Configure(EntityTypeBuilder<AcademyMfaChallenge> builder)
    {
        builder.ToTable("mfa_challenges", AcademyIamDbContext.Schema);
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ChallengeTokenHash).IsRequired().HasMaxLength(128);
        builder.HasIndex(x => x.ChallengeTokenHash).IsUnique();
        builder.HasIndex(x => x.AcademyAccountId);
    }
}
