using Cohesio.IAM.Infrastructure.Academy.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Configurations;

/// <summary>
/// EF Core entity configuration for <see cref="AcademyPasswordResetToken"/> inside <c>academy_iam.password_reset_tokens</c>.
/// </summary>
internal sealed class AcademyPasswordResetTokenConfiguration : IEntityTypeConfiguration<AcademyPasswordResetToken>
{
    public void Configure(EntityTypeBuilder<AcademyPasswordResetToken> builder)
    {
        builder.ToTable("password_reset_tokens", AcademyIamDbContext.Schema);
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TokenHash).IsRequired().HasMaxLength(128);
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => x.AcademyAccountId);
    }
}
