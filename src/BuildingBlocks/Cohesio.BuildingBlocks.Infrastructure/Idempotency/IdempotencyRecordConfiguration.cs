using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.BuildingBlocks.Infrastructure.Idempotency;

/// <summary>
/// Standardized EF Core entity configuration for <see cref="IdempotencyRecord"/>, enforcing unique
/// composite constraints on <c>(Key, Scope, ScopeId, OperationName)</c> inside the owning module's schema.
/// </summary>
public sealed class IdempotencyRecordConfiguration(string? schema = null) : IEntityTypeConfiguration<IdempotencyRecord>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        if (string.IsNullOrWhiteSpace(schema))
            builder.ToTable("idempotency_records");
        else
            builder.ToTable("idempotency_records", schema);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Key).IsRequired().HasMaxLength(128);
        builder.Property(x => x.Scope).IsRequired().HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.OperationName).IsRequired().HasMaxLength(128);
        builder.Property(x => x.RequestHash).IsRequired().HasMaxLength(128);
        builder.Property(x => x.HashAlgorithm).IsRequired().HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.FailureCode).HasMaxLength(128);

        builder.HasIndex(x => new { x.Key, x.Scope, x.ScopeId, x.OperationName }).IsUnique();
        builder.HasIndex(x => x.ExpiresAtUtc);
    }
}
