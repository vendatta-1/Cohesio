using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.BuildingBlocks.Infrastructure.Idempotency.Configurations;

/// <summary>
/// Configures the Entity Framework mapping for persisted idempotency records.
/// </summary>
public sealed class IdempotencyRecordConfiguration
    : IEntityTypeConfiguration<IdempotencyRecord>
{
    /// <summary>Configures the table, columns, and uniqueness constraint for idempotency records.</summary>
    /// <param name="builder">The builder used to configure the <see cref="IdempotencyRecord"/> entity.</param>
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("IdempotencyRecords");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Key)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.OperationName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.RequestHash)
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(x => x.HashAlgorithm)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Scope)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Response);

        builder.Property(x => x.FailureCode)
            .HasMaxLength(200);

        builder.HasIndex(x => new
            {
                x.Scope,
                x.ScopeId,
                x.OperationName,
                x.Key
            })
            .IsUnique();
    }
}