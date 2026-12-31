using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Academy.Accounts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Configurations;

/// <summary>EF Core mapping configuration for <see cref="AcademyAccount"/> inside an Academy database.</summary>
internal sealed class AcademyAccountConfiguration : IEntityTypeConfiguration<AcademyAccount>
{
    /// <summary>Configures keys, conversions, uniqueness constraints, concurrency token, and audit columns.</summary>
    public void Configure(EntityTypeBuilder<AcademyAccount> builder)
    {
        builder.ToTable("accounts");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new AcademyAccountId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.AcademyId).IsRequired();

        builder.Property(x => x.IdentityUserId)
            .HasConversion(id => id.Value, value => new AcademyIdentityUserId(value))
            .IsRequired();

        builder.Property(x => x.LoginIdentifier).HasMaxLength(256).IsRequired();
        builder.Property(x => x.NormalizedLoginIdentifier).HasMaxLength(256).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.EmailConfirmed).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.ActivatedAtUtc);
        builder.Property(x => x.SuspendedAtUtc);
        builder.Property(x => x.DeactivatedAtUtc);
        builder.Property(x => x.SecurityStampVersion).IsConcurrencyToken().IsRequired();

        builder.ConfigureAuditMetadata<AcademyAccount, AcademyAccountId>();

        builder.HasIndex(x => x.IdentityUserId).IsUnique();
        builder.HasIndex(x => new { x.AcademyId, x.NormalizedLoginIdentifier }).IsUnique();
        builder.HasIndex(x => x.Status);
    }
}
