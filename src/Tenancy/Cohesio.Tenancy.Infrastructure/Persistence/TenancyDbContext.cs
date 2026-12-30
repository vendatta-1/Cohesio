using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Inbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.Tenancy.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Tenancy.Infrastructure.Persistence;

/// <summary>Control Plane DbContext owning Tenancy aggregates under the <c>tenancy</c> PostgreSQL schema.</summary>
public sealed class TenancyDbContext(DbContextOptions<TenancyDbContext> options) : DbContext(options)
{
    public const string Schema = "tenancy";

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Academy> Academies => Set<Academy>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<AcademyDomain> AcademyDomains => Set<AcademyDomain>();
    public DbSet<AcademyDatabaseRegistration> DatabaseRegistrations => Set<AcademyDatabaseRegistration>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Tenant>(b =>
        {
            b.ToTable("tenants", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired().HasMaxLength(200);
            b.Property(x => x.NormalizedName).IsRequired().HasMaxLength(200);
            b.Property(x => x.LegalName).HasMaxLength(250);
            b.Property(x => x.OrganizationType).HasMaxLength(100);
            b.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();
            b.HasIndex(x => x.NormalizedName).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<Academy>(b =>
        {
            b.ToTable("academies", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired().HasMaxLength(200);
            b.Property(x => x.DisplayName).IsRequired().HasMaxLength(200);
            b.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();
            b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => x.TenantId);
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<Branch>(b =>
        {
            b.ToTable("branches", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired().HasMaxLength(200);
            b.Property(x => x.Code).HasMaxLength(50);
            b.Property(x => x.Location).HasMaxLength(300);
            b.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();
            b.HasOne<Academy>().WithMany().HasForeignKey(x => x.AcademyId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => x.AcademyId);
            b.HasIndex(x => new { x.AcademyId, x.Code }).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<AcademyDomain>(b =>
        {
            b.ToTable("academy_domains", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Hostname).IsRequired().HasMaxLength(255);
            b.Property(x => x.NormalizedHostname).IsRequired().HasMaxLength(255);
            b.Property(x => x.DomainType).IsRequired().HasConversion<string>().HasMaxLength(40);
            b.Property(x => x.VerificationStatus).IsRequired().HasConversion<string>().HasMaxLength(32);
            b.HasOne<Academy>().WithMany().HasForeignKey(x => x.AcademyId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => x.NormalizedHostname).IsUnique();
            b.HasIndex(x => x.AcademyId);
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<AcademyDatabaseRegistration>(b =>
        {
            b.ToTable("academy_database_registrations", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.DatabaseIdentifier).IsRequired().HasMaxLength(150);
            b.Property(x => x.Provider).IsRequired().HasMaxLength(50);
            b.Property(x => x.ConnectionKey).IsRequired().HasMaxLength(150);
            b.Property(x => x.ProvisioningStatus).IsRequired().HasConversion<string>().HasMaxLength(32);
            b.HasOne<Academy>().WithMany().HasForeignKey(x => x.AcademyId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(x => x.AcademyId).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.ConfigureOutboxAndInbox(Schema);
        modelBuilder.ConfigureIdempotencyRecords(Schema);
    }
}
