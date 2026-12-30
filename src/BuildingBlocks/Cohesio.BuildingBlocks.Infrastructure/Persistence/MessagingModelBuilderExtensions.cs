using System;
using Cohesio.BuildingBlocks.Infrastructure.Inbox;
using Cohesio.BuildingBlocks.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// EF Core <see cref="ModelBuilder"/> extension helpers allowing any module DbContext to adopt
/// standardized Cohesio Outbox and Inbox tables inside its own database schema.
/// </summary>
public static class MessagingModelBuilderExtensions
{
    /// <summary>Registers <see cref="OutboxMessageConfiguration"/> and <see cref="InboxMessageConfiguration"/> in <paramref name="schema"/>.</summary>
    public static ModelBuilder ConfigureOutboxAndInbox(
        this ModelBuilder modelBuilder,
        string? schema = null)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration(schema));
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration(schema));
        return modelBuilder;
    }
}
