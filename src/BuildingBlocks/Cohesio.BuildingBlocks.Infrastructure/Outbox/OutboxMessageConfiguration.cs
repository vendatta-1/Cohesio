using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.BuildingBlocks.Infrastructure.Outbox;

/// <summary>
/// Standardized EF Core entity configuration for <see cref="OutboxMessage"/> mapped to <c>outbox_messages</c>
/// inside the owning module's PostgreSQL schema.
/// </summary>
public sealed class OutboxMessageConfiguration(string? schema = null) : IEntityTypeConfiguration<OutboxMessage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        if (string.IsNullOrWhiteSpace(schema))
            builder.ToTable("outbox_messages");
        else
            builder.ToTable("outbox_messages", schema);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.MessageType).IsRequired().HasMaxLength(200);
        builder.Property(x => x.SchemaVersion).IsRequired();
        builder.Property(x => x.Payload).IsRequired();
        builder.Property(x => x.OccurredAtUtc).IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.AttemptCount).IsRequired();
        builder.Property(x => x.NextAttemptAtUtc).IsRequired();
        builder.Property(x => x.LastError).HasMaxLength(2000);
        builder.Property(x => x.ClaimedBy).HasMaxLength(128);

        builder.HasIndex(x => new { x.Status, x.NextAttemptAtUtc });
        builder.HasIndex(x => new { x.Status, x.LeaseExpiresAtUtc });
        builder.HasIndex(x => x.CreatedAtUtc);
    }
}
