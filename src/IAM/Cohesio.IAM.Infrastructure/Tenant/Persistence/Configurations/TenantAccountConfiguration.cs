using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Configurations;

internal sealed class TenantAccountConfiguration : IEntityTypeConfiguration<TenantAccount>
{
    public void Configure(EntityTypeBuilder<TenantAccount> builder)
    {
        builder.ToTable("accounts");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new TenantAccountId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.IdentityUserId)
            .HasConversion(id => id.Value, value => new TenantIdentityUserId(value))
            .IsRequired();

        builder.Property(x => x.DisplayName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ContactEmail).HasMaxLength(256).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.ActivatedAtUtc);
        builder.Property(x => x.SuspendedAtUtc);
        builder.Property(x => x.DeactivatedAtUtc);
        builder.Property(x => x.SecurityVersion).IsConcurrencyToken().IsRequired();

        builder.ConfigureAuditMetadata<TenantAccount, TenantAccountId>();

        builder.HasIndex(x => x.IdentityUserId).IsUnique();
        builder.HasIndex(x => x.Status);
    }
}
