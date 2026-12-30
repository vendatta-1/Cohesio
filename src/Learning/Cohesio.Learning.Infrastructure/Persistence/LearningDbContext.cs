using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Inbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.Learning.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Learning.Infrastructure.Persistence;

/// <summary>EF Core DbContext for the Academy-scoped Learning &amp; Enrollment module (<c>learning</c> schema).</summary>
public sealed class LearningDbContext(DbContextOptions<LearningDbContext> options) : DbContext(options)
{
    public const string Schema = "learning";

    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<LessonProgress> LessonProgress => Set<LessonProgress>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Enrollment>(b =>
        {
            b.ToTable("enrollments", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.Property(x => x.ProgressPercentage).HasPrecision(5, 2);
            b.HasIndex(x => new { x.AcademyId, x.CohortId, x.AcademyAccountId });
            b.HasIndex(x => new { x.AcademyId, x.AcademyAccountId });
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<LessonProgress>(b =>
        {
            b.ToTable("lesson_progress", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.HasIndex(x => new { x.EnrollmentId, x.LessonId }).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.ConfigureOutboxAndInbox(Schema);
        modelBuilder.ConfigureIdempotencyRecords(Schema);
    }
}
