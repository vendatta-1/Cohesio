using Cohesio.IAM.Infrastructure.Platform.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence.Configurations;

/// <summary>
/// EF Core entity configuration for <see cref="PlatformAuthSession"/> inside <c>platform_iam.auth_sessions</c>.
/// </summary>
internal sealed class PlatformAuthSessionConfiguration : IEntityTypeConfiguration<PlatformAuthSession>
{
    public void Configure(EntityTypeBuilder<PlatformAuthSession> builder)
    {
        builder.ToTable("auth_sessions", PlatformIamDbContext.Schema);
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RefreshTokenHash).IsRequired().HasMaxLength(128);
        builder.Property(x => x.Assurance).IsRequired().HasConversion<string>().HasMaxLength(16);
        builder.Property(x => x.UserAgent).HasMaxLength(512);
        builder.Property(x => x.IpAddress).HasMaxLength(64);

        builder.HasIndex(x => x.RefreshTokenHash).IsUnique();
        builder.HasIndex(x => x.PlatformOperatorId);
        builder.HasIndex(x => x.TokenFamilyId);
    }
}
