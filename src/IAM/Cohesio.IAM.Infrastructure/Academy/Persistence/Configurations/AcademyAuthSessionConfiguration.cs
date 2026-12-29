using Cohesio.IAM.Infrastructure.Academy.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Configurations;

/// <summary>
/// EF Core entity configuration for <see cref="AcademyAuthSession"/> inside <c>academy_iam.auth_sessions</c>.
/// </summary>
internal sealed class AcademyAuthSessionConfiguration : IEntityTypeConfiguration<AcademyAuthSession>
{
    public void Configure(EntityTypeBuilder<AcademyAuthSession> builder)
    {
        builder.ToTable("auth_sessions", AcademyIamDbContext.Schema);
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RefreshTokenHash).IsRequired().HasMaxLength(128);
        builder.Property(x => x.Assurance).IsRequired().HasConversion<string>().HasMaxLength(16);
        builder.Property(x => x.UserAgent).HasMaxLength(512);
        builder.Property(x => x.IpAddress).HasMaxLength(64);

        builder.HasIndex(x => x.RefreshTokenHash).IsUnique();
        builder.HasIndex(x => x.AcademyAccountId);
        builder.HasIndex(x => x.TokenFamilyId);
    }
}
