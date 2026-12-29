using Cohesio.IAM.Infrastructure.Platform.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence.Configurations;

/// <summary>
/// EF Core entity configuration for <see cref="PlatformPasswordResetToken"/> inside <c>platform_iam.password_reset_tokens</c>.
/// </summary>
internal sealed class PlatformPasswordResetTokenConfiguration : IEntityTypeConfiguration<PlatformPasswordResetToken>
{
    public void Configure(EntityTypeBuilder<PlatformPasswordResetToken> builder)
    {
        builder.ToTable("password_reset_tokens", PlatformIamDbContext.Schema);
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TokenHash).IsRequired().HasMaxLength(128);
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => x.PlatformOperatorId);
    }
}
