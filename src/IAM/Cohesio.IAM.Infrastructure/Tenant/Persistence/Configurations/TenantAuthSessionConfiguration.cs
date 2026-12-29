using Cohesio.IAM.Infrastructure.Tenant.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Configurations;

/// <summary>
/// EF Core entity configuration for <see cref="TenantAuthSession"/> inside <c>tenant_iam.auth_sessions</c>.
/// </summary>
internal sealed class TenantAuthSessionConfiguration : IEntityTypeConfiguration<TenantAuthSession>
{
    public void Configure(EntityTypeBuilder<TenantAuthSession> builder)
    {
        builder.ToTable("auth_sessions", TenantIamDbContext.Schema);
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RefreshTokenHash).IsRequired().HasMaxLength(128);
        builder.Property(x => x.Assurance).IsRequired().HasConversion<string>().HasMaxLength(16);
        builder.Property(x => x.UserAgent).HasMaxLength(512);
        builder.Property(x => x.IpAddress).HasMaxLength(64);

        builder.HasIndex(x => x.RefreshTokenHash).IsUnique();
        builder.HasIndex(x => x.TenantAccountId);
        builder.HasIndex(x => x.TokenFamilyId);
    }
}
