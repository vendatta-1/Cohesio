using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Domain.Platform.Operators;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence.Configurations;

internal sealed class PlatformOperatorConfiguration : IEntityTypeConfiguration<PlatformOperator>
{
    public void Configure(EntityTypeBuilder<PlatformOperator> builder)
    {
        builder.ToTable("platform_operators");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasConversion(id => id.Value, value => new PlatformOperatorId(value))
            .ValueGeneratedNever();

        builder.Property(x => x.IdentityUserId)
            .HasConversion(id => id.Value, value => new PlatformIdentityUserId(value))
            .IsRequired();

        builder.Property(x => x.DisplayName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.ActivatedAtUtc);
        builder.Property(x => x.SuspendedAtUtc);
        builder.Property(x => x.DeactivatedAtUtc);

        builder.Property(x => x.SecurityVersion)
            .IsConcurrencyToken()
            .IsRequired();

        builder.ConfigureAuditMetadata<PlatformOperator, PlatformOperatorId>();

        builder.HasIndex(x => x.IdentityUserId)
            .IsUnique();

        builder.HasIndex(x => x.Status);
    }
}
