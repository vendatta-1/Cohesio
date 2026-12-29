using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Memberships;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Configurations;

/// <summary>EF Core mapping configuration for <see cref="AcademyMembership"/> enforcing unique account-to-membership mapping.</summary>
internal sealed class AcademyMembershipConfiguration : IEntityTypeConfiguration<AcademyMembership>
{
    /// <summary>Configures keys, strongly typed ID conversions, concurrency token, and indexes.</summary>
    public void Configure(EntityTypeBuilder<AcademyMembership> builder)
    {
        builder.ToTable("memberships");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new AcademyMembershipId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.AcademyId).IsRequired();

        builder.Property(x => x.AcademyAccountId)
            .HasConversion(id => id.Value, value => new AcademyAccountId(value))
            .IsRequired();

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.JoinedAtUtc);
        builder.Property(x => x.SuspendedAtUtc);
        builder.Property(x => x.RevokedAtUtc);
        builder.Property(x => x.RevocationReason).HasMaxLength(500);
        builder.Property(x => x.Version).IsConcurrencyToken().IsRequired();

        builder.ConfigureAuditMetadata<AcademyMembership, AcademyMembershipId>();

        builder.HasIndex(x => x.AcademyAccountId).IsUnique();
        builder.HasIndex(x => new { x.AcademyId, x.Status });
    }
}
