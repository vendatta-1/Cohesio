using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Inbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Infrastructure.Inbox;
using Cohesio.BuildingBlocks.Infrastructure.Outbox;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Cohesio.BuildingBlocks.Infrastructure.Tests;

/// <summary>
/// Unit tests verifying BuildingBlocks Outbox lease-based batch processing (dispatch, exponential backoff retry,
/// dead-lettering, and expired-lease recovery) and Inbox deduplication idempotency.
/// </summary>
public sealed class OutboxAndInboxTests
{
    private sealed class TestMessagingDbContext(DbContextOptions<TestMessagingDbContext> options)
        : DbContext(options)
    {
        public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
        public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ConfigureOutboxAndInbox();
        }
    }

    private sealed class FakeClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = now;
    }

    private sealed class StubOutboxProcessor(string messageType, Func<OutboxMessage, Task> handler)
        : IOutboxMessageProcessor
    {
        public bool CanHandle(string type) => type == messageType;
        public Task ProcessAsync(OutboxMessage message, CancellationToken cancellationToken = default) => handler(message);
    }

    private static TestMessagingDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<TestMessagingDbContext>()
            .UseInMemoryDatabase($"bb-msg-{Guid.NewGuid():N}")
            .Options);

    [Fact]
    public async Task OutboxProcessor_dispatches_pending_recovers_expired_lease_and_dead_letters_after_max_attempts()
    {
        await using var db = CreateContext();
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));
        var writer = new EfOutboxWriter<TestMessagingDbContext>(db);

        var dispatchedIds = new List<Guid>();
        var failAttempts = 0;

        var okMsg = OutboxMessage.Create("test.ok.v1", 1, "{\"ok\":true}", clock.UtcNow, clock.UtcNow);
        var expiredLeaseMsg = OutboxMessage.Create("test.ok.v1", 1, "{\"lease\":true}", clock.UtcNow.AddMinutes(-5), clock.UtcNow.AddMinutes(-5));
        expiredLeaseMsg.Claim("crashed-worker", clock.UtcNow.AddMinutes(-5), TimeSpan.FromSeconds(30));

        var failingMsg = OutboxMessage.Create("test.fail.v1", 1, "{\"fail\":true}", clock.UtcNow, clock.UtcNow);

        await writer.EnqueueAsync(okMsg);
        await writer.EnqueueAsync(expiredLeaseMsg);
        await writer.EnqueueAsync(failingMsg);
        await db.SaveChangesAsync();

        var options = Options.Create(new OutboxDispatchOptions
        {
            BatchSize = 10,
            MaxAttempts = 2,
            BaseRetryDelaySeconds = 5,
            LeaseDurationSeconds = 30
        });

        var processors = new IOutboxMessageProcessor[]
        {
            new StubOutboxProcessor("test.ok.v1", m =>
            {
                dispatchedIds.Add(m.Id);
                return Task.CompletedTask;
            }),
            new StubOutboxProcessor("test.fail.v1", _ =>
            {
                failAttempts++;
                throw new InvalidOperationException("SMTP down");
            })
        };

        var service = new OutboxProcessorService<TestMessagingDbContext>(
            db,
            processors,
            clock,
            options,
            NullLogger<OutboxProcessorService<TestMessagingDbContext>>.Instance);

        // First batch: dispatches okMsg + recovers & dispatches expiredLeaseMsg + schedules retry for failingMsg
        var count1 = await service.ProcessBatchAsync();
        Assert.Equal(3, count1);
        Assert.Contains(okMsg.Id, dispatchedIds);
        Assert.Contains(expiredLeaseMsg.Id, dispatchedIds);
        Assert.Equal(OutboxMessageStatus.Dispatched, okMsg.Status);
        Assert.Equal(OutboxMessageStatus.Dispatched, expiredLeaseMsg.Status);
        Assert.Equal(OutboxMessageStatus.Pending, failingMsg.Status);
        Assert.Equal(1, failAttempts);

        // Second attempt after backoff elapses -> exhausts MaxAttempts (2) and moves to DeadLettered
        clock.UtcNow = failingMsg.NextAttemptAtUtc.AddSeconds(1);
        var count2 = await service.ProcessBatchAsync();
        Assert.Equal(1, count2);
        Assert.Equal(2, failAttempts);
        Assert.Equal(OutboxMessageStatus.DeadLettered, failingMsg.Status);
        Assert.Contains("SMTP down", failingMsg.LastError);
    }

    [Fact]
    public async Task InboxStore_enforces_idempotent_deduplication_and_supports_retry_after_failure()
    {
        await using var db = CreateContext();
        var clock = new FakeClock(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));
        var inbox = new EfInboxStore<TestMessagingDbContext>(db, clock);

        var msgId = Guid.NewGuid();
        Assert.Equal(
            InboxAcquisitionStatus.Acquired,
            await inbox.TryBeginProcessAsync("IAM.TenantSuspendedConsumer", msgId, "tenancy.tenant-suspended.v1", 1));

        // While still Received (in progress), duplicate sees AlreadyProcessing
        Assert.Equal(
            InboxAcquisitionStatus.AlreadyProcessing,
            await inbox.TryBeginProcessAsync("IAM.TenantSuspendedConsumer", msgId, "tenancy.tenant-suspended.v1", 1));

        // Mark Failed -> allows controlled retry
        await inbox.MarkFailedAsync("IAM.TenantSuspendedConsumer", msgId, "Transient lock timeout");
        Assert.Equal(
            InboxAcquisitionStatus.Acquired,
            await inbox.TryBeginProcessAsync("IAM.TenantSuspendedConsumer", msgId, "tenancy.tenant-suspended.v1", 1));

        // Mark Processed -> subsequent duplicate delivery is deduplicated!
        await inbox.MarkProcessedAsync("IAM.TenantSuspendedConsumer", msgId);
        Assert.Equal(
            InboxAcquisitionStatus.AlreadyProcessed,
            await inbox.TryBeginProcessAsync("IAM.TenantSuspendedConsumer", msgId, "tenancy.tenant-suspended.v1", 1));

        // Distinct consumer still acquires the same message independently
        Assert.Equal(
            InboxAcquisitionStatus.Acquired,
            await inbox.TryBeginProcessAsync("Audit.TenantSuspendedConsumer", msgId, "tenancy.tenant-suspended.v1", 1));
    }
}
