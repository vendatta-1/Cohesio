using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Inbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.Offerings.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Offerings.Infrastructure.Persistence;

/// <summary>EF Core DbContext for the Academy-scoped Course Offerings module (<c>offerings</c> schema).</summary>
public sealed class OfferingsDbContext(DbContextOptions<OfferingsDbContext> options) : DbContext(options)
{
    public const string Schema = "offerings";

    public DbSet<BranchCourseAvailability> BranchCourseAvailabilities => Set<BranchCourseAvailability>();
    public DbSet<CourseOffering> CourseOfferings => Set<CourseOffering>();
    public DbSet<Cohort> Cohorts => Set<Cohort>();
    public DbSet<OfferingInstructorAssignment> InstructorAssignments => Set<OfferingInstructorAssignment>();
    public DbSet<ScheduledSession> ScheduledSessions => Set<ScheduledSession>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<BranchCourseAvailability>(b =>
        {
            b.ToTable("branch_course_availabilities", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.Property(x => x.Notes).HasMaxLength(1000);
            b.HasIndex(x => new { x.AcademyId, x.BranchId, x.CourseId }).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<CourseOffering>(b =>
        {
            b.ToTable("course_offerings", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.DeliveryMode).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.Property(x => x.PriceAmount).HasPrecision(18, 2);
            b.Property(x => x.Currency).HasMaxLength(10).IsRequired();
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();
            b.HasIndex(x => new { x.AcademyId, x.BranchId, x.Status });
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<Cohort>(b =>
        {
            b.ToTable("cohorts", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.TimeZone).HasMaxLength(100).IsRequired();
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.HasIndex(x => new { x.CourseOfferingId, x.Status });
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<OfferingInstructorAssignment>(b =>
        {
            b.ToTable("offering_instructor_assignments", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.RoleLabel).HasMaxLength(100).IsRequired();
            b.HasIndex(x => new { x.CourseOfferingId, x.InstructorPersonId }).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<ScheduledSession>(b =>
        {
            b.ToTable("scheduled_sessions", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.MeetingUrl).HasMaxLength(1000);
            b.Property(x => x.LocationLabel).HasMaxLength(200);
            b.HasIndex(x => new { x.CohortId, x.StartsAtUtc });
            b.ConfigureAuditMetadata();
        });

        modelBuilder.ConfigureOutboxAndInbox(Schema);
        modelBuilder.ConfigureIdempotencyRecords(Schema);
    }
}
