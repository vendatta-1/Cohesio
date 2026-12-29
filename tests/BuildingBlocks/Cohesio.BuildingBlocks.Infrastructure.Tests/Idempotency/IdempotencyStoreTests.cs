using System;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.BuildingBlocks.Infrastructure.Auditing;
using Cohesio.BuildingBlocks.Infrastructure.Idempotency;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Cohesio.BuildingBlocks.Infrastructure.Tests.Idempotency;

/// <summary>
/// End-to-end EF Core tests for <see cref="IdempotencyStore{TContext}"/>, <see cref="IdempotencyRecordConfiguration"/>,
/// <see cref="IdempotencyRequestHasher"/>, and <see cref="AuditingSaveChangesInterceptor"/> public-flow support.
/// </summary>
public sealed class IdempotencyStoreTests
{
    private readonly record struct TestEntityId(Guid Value) : IStronglyTypedId
    {
        public bool IsEmpty => Value == Guid.Empty;
    }

    private sealed class TestAuditableEntity : BaseEntity<TestEntityId>
    {
        private TestAuditableEntity() : base(default) { }
        public TestAuditableEntity(TestEntityId id) : base(id) { }
    }

    private sealed class TestClock(DateTimeOffset initialUtc) : IClock
    {
        public DateTimeOffset UtcNow { get; private set; } = initialUtc;
        public void Advance(TimeSpan delta) => UtcNow = UtcNow.Add(delta);
    }

    private sealed class NullActor : ICurrentActor
    {
        public ActorReference? Actor => null;
    }

    private sealed class TestIdempotencyDbContext(DbContextOptions<TestIdempotencyDbContext> options) : DbContext(options)
    {
        public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
        public DbSet<TestAuditableEntity> AuditableEntities => Set<TestAuditableEntity>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ConfigureIdempotencyRecords("test_schema");
            modelBuilder.Entity<TestAuditableEntity>(b =>
            {
                b.HasKey(x => x.Id);
                b.Property(x => x.Id).HasConversion(id => id.Value, g => new TestEntityId(g));
                b.ConfigureAuditMetadata<TestAuditableEntity, TestEntityId>();
            });
        }
    }

    [Fact]
    public async Task IdempotencyStore_acquires_replays_detects_conflict_retains_failure_and_reacquires_after_expiry()
    {
        var clock = new TestClock(new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero));
        var options = new DbContextOptionsBuilder<TestIdempotencyDbContext>()
            .UseInMemoryDatabase($"idem-{Guid.NewGuid():N}")
            .Options;

        await using var db = new TestIdempotencyDbContext(options);
        var store = new IdempotencyStore<TestIdempotencyDbContext>(db, clock);

        var tenantId = Guid.NewGuid();
        var hash1 = IdempotencyRequestHasher.ComputeSha256(new { Email = "a@b.com" });
        var hash2 = IdempotencyRequestHasher.ComputeSha256(new { Email = "different@b.com" });

        var req1 = new IdempotencyRequest("key-1", IdempotencyScope.Tenant, tenantId, "InviteAdmin", hash1);

        var acquired = await store.TryAcquireAsync(req1);
        Assert.Equal(IdempotencyAcquisitionStatus.Acquired, acquired.Status);

        // Concurrent processing check
        var inProgress = await store.TryAcquireAsync(req1);
        Assert.Equal(IdempotencyAcquisitionStatus.AlreadyProcessing, inProgress.Status);

        // Complete and replay
        await store.CompleteAsync(acquired.Record!.Id, "{\"id\":\"123\"}", clock.UtcNow.AddMinutes(30));
        var replayed = await store.TryAcquireAsync(req1);
        Assert.Equal(IdempotencyAcquisitionStatus.AlreadyCompleted, replayed.Status);
        Assert.Equal("{\"id\":\"123\"}", replayed.Record!.Response);

        // Conflict when payload hash differs
        var conflictReq = new IdempotencyRequest("key-1", IdempotencyScope.Tenant, tenantId, "InviteAdmin", hash2);
        var conflict = await store.TryAcquireAsync(conflictReq);
        Assert.Equal(IdempotencyAcquisitionStatus.Conflict, conflict.Status);

        // Expiry allows clean re-acquisition
        clock.Advance(TimeSpan.FromMinutes(31));
        var reacquired = await store.TryAcquireAsync(req1);
        Assert.Equal(IdempotencyAcquisitionStatus.Acquired, reacquired.Status);

        // Failed record is retained
        await store.FailAsync(reacquired.Record!.Id, "DOWNSTREAM_ERROR");
        var failed = await store.TryAcquireAsync(req1);
        Assert.Equal(IdempotencyAcquisitionStatus.Failed, failed.Status);
        Assert.Equal("DOWNSTREAM_ERROR", failed.Record!.FailureCode);
    }

    [Fact]
    public async Task AuditingInterceptor_allows_explicit_domain_system_audit_when_http_actor_is_null_and_rejects_unaudited_entity()
    {
        var clock = new TestClock(new DateTimeOffset(2026, 12, 29, 12, 0, 0, TimeSpan.Zero));
        var interceptor = new AuditingSaveChangesInterceptor(
            NullLogger<AuditingSaveChangesInterceptor>.Instance,
            new NullActor(),
            clock);

        var options = new DbContextOptionsBuilder<TestIdempotencyDbContext>()
            .UseInMemoryDatabase($"audit-{Guid.NewGuid():N}")
            .AddInterceptors(interceptor)
            .Options;

        await using var db = new TestIdempotencyDbContext(options);

        // Entity whose domain factory explicitly set System audit metadata (e.g., public student registration) saves cleanly
        var systemEntity = new TestAuditableEntity(new TestEntityId(Guid.NewGuid()));
        systemEntity.SetCreatedAudit(clock.UtcNow, new ActorReference(Guid.NewGuid(), ActorType.System, IdentityContext.Academy, Guid.NewGuid()));
        db.AuditableEntities.Add(systemEntity);
        await db.SaveChangesAsync();

        // Entity with NO audit metadata and NO current actor MUST still throw fail-closed
        var unauditedEntity = new TestAuditableEntity(new TestEntityId(Guid.NewGuid()));
        db.AuditableEntities.Add(unauditedEntity);
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }
}
