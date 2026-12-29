using System;
using Cohesio.BuildingBlocks.Infrastructure.Idempotency;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// EF Core <see cref="ModelBuilder"/> extension helpers allowing any module DbContext to adopt
/// standardized Cohesio idempotency persistence in its own database schema.
/// </summary>
public static class IdempotencyModelBuilderExtensions
{
    /// <summary>Registers <see cref="IdempotencyRecordConfiguration"/> in <paramref name="schema"/>.</summary>
    public static ModelBuilder ConfigureIdempotencyRecords(
        this ModelBuilder modelBuilder,
        string? schema = null)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfiguration(new IdempotencyRecordConfiguration(schema));
        return modelBuilder;
    }
}
