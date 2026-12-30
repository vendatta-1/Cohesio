using Cohesio.Billing.Domain;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Inbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Billing.Infrastructure.Persistence;

/// <summary>Control Plane DbContext owning Subscription &amp; Billing entities under the <c>billing</c> schema.</summary>
public sealed class BillingDbContext(DbContextOptions<BillingDbContext> options) : DbContext(options)
{
    public const string Schema = "billing";

    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<PlanVersion> PlanVersions => Set<PlanVersion>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<BillingRecord> BillingRecords => Set<BillingRecord>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Plan>(b =>
        {
            b.ToTable("plans", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Code).IsRequired().HasMaxLength(80);
            b.Property(x => x.Name).IsRequired().HasMaxLength(150);
            b.Property(x => x.Description).HasMaxLength(500);
            b.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(32);
            b.HasIndex(x => x.Code).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<PlanVersion>(b =>
        {
            b.ToTable("plan_versions", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Price).HasPrecision(18, 2);
            b.Property(x => x.Currency).IsRequired().HasMaxLength(10);
            b.Property(x => x.BillingInterval).IsRequired().HasConversion<string>().HasMaxLength(24);
            b.HasOne<Plan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => new { x.PlanId, x.VersionNumber }).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<Subscription>(b =>
        {
            b.ToTable("subscriptions", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();
            b.HasIndex(x => x.TenantId);
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<BillingRecord>(b =>
        {
            b.ToTable("billing_records", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Amount).HasPrecision(18, 2);
            b.Property(x => x.Currency).IsRequired().HasMaxLength(10);
            b.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(32);
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.SubscriptionId);
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<Payment>(b =>
        {
            b.ToTable("payments", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Amount).HasPrecision(18, 2);
            b.Property(x => x.Currency).IsRequired().HasMaxLength(10);
            b.Property(x => x.Provider).IsRequired().HasMaxLength(64);
            b.Property(x => x.ProviderReference).IsRequired().HasMaxLength(200);
            b.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(32);
            b.HasIndex(x => new { x.Provider, x.ProviderReference }).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.ConfigureOutboxAndInbox(Schema);
        modelBuilder.ConfigureIdempotencyRecords(Schema);
    }
}
