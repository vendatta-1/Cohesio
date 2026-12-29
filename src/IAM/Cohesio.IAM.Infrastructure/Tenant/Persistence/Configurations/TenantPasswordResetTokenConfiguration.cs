using Cohesio.IAM.Infrastructure.Tenant.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Configurations;

/// <summary>
/// EF Core entity configuration for <see cref="TenantPasswordResetToken"/> inside <c>tenant_iam.password_reset_tokens</c>.
/// </summary>
internal sealed class TenantPasswordResetTokenConfiguration : IEntityTypeConfiguration<TenantPasswordResetToken>
{
    public void Configure(EntityTypeBuilder<TenantPasswordResetToken> builder)
    {
        builder.ToTable("password_reset_tokens", TenantIamDbContext.Schema);
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TokenHash).IsRequired().HasMaxLength(128);
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => x.TenantAccountId);
    }
}
