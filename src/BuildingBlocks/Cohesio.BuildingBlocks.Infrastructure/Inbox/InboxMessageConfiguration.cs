using Cohesio.BuildingBlocks.Application.Abstractions.Inbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cohesio.BuildingBlocks.Infrastructure.Inbox;

/// <summary>
/// Standardized EF Core entity configuration for <see cref="InboxMessage"/> mapped to <c>inbox_messages</c>
/// inside the owning module's PostgreSQL schema with <c>UNIQUE (consumer_name, message_id)</c>.
/// </summary>
public sealed class InboxMessageConfiguration(string? schema = null) : IEntityTypeConfiguration<InboxMessage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<InboxMessage> builder)
    {
        if (string.IsNullOrWhiteSpace(schema))
            builder.ToTable("inbox_messages");
        else
            builder.ToTable("inbox_messages", schema);

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ConsumerName).IsRequired().HasMaxLength(150);
        builder.Property(x => x.MessageId).IsRequired();
        builder.Property(x => x.MessageType).IsRequired().HasMaxLength(200);
        builder.Property(x => x.SchemaVersion).IsRequired();
        builder.Property(x => x.ReceivedAtUtc).IsRequired();
        builder.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Error).HasMaxLength(2000);

        builder.HasIndex(x => new { x.ConsumerName, x.MessageId }).IsUnique();
        builder.HasIndex(x => x.Status);
    }
}
