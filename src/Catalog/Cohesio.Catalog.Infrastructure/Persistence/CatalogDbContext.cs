using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Inbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.Catalog.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Catalog.Infrastructure.Persistence;

/// <summary>EF Core DbContext for the Academy-scoped Catalog &amp; Curriculum module (<c>catalog</c> schema).</summary>
public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public const string Schema = "catalog";

    public DbSet<CourseCategory> CourseCategories => Set<CourseCategory>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseVersion> CourseVersions => Set<CourseVersion>();
    public DbSet<LearningOutcome> LearningOutcomes => Set<LearningOutcome>();
    public DbSet<CurriculumSection> CurriculumSections => Set<CurriculumSection>();
    public DbSet<CurriculumLesson> CurriculumLessons => Set<CurriculumLesson>();
    public DbSet<ContentBlock> ContentBlocks => Set<ContentBlock>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<CourseCategory>(b =>
        {
            b.ToTable("course_categories", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(150).IsRequired();
            b.Property(x => x.Slug).HasMaxLength(150).IsRequired();
            b.Property(x => x.Description).HasMaxLength(1000);
            b.HasIndex(x => new { x.AcademyId, x.Slug }).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<Course>(b =>
        {
            b.ToTable("courses", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.Slug).HasMaxLength(200).IsRequired();
            b.Property(x => x.Summary).HasMaxLength(500);
            b.Property(x => x.Description).HasMaxLength(8000);
            b.Property(x => x.ThumbnailUrl).HasMaxLength(500);
            b.Property(x => x.LanguageCode).HasMaxLength(16).IsRequired();
            b.Property(x => x.DifficultyLevel).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.Property(x => x.Visibility).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();
            b.HasIndex(x => new { x.AcademyId, x.Slug }).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<CourseVersion>(b =>
        {
            b.ToTable("course_versions", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.Property(x => x.ChangeSummary).HasMaxLength(500);
            b.HasIndex(x => new { x.CourseId, x.VersionNumber }).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<LearningOutcome>(b =>
        {
            b.ToTable("learning_outcomes", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Statement).HasMaxLength(500).IsRequired();
            b.HasIndex(x => new { x.CourseVersionId, x.SortOrder });
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<CurriculumSection>(b =>
        {
            b.ToTable("curriculum_sections", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.Summary).HasMaxLength(1000);
            b.HasIndex(x => new { x.CourseVersionId, x.SortOrder });
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<CurriculumLesson>(b =>
        {
            b.ToTable("curriculum_lessons", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Title).HasMaxLength(200).IsRequired();
            b.Property(x => x.Summary).HasMaxLength(1000);
            b.HasIndex(x => new { x.CourseVersionId, x.SectionId, x.SortOrder });
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<ContentBlock>(b =>
        {
            b.ToTable("content_blocks", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.BlockType).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.Property(x => x.Title).HasMaxLength(200);
            b.Property(x => x.MediaUrl).HasMaxLength(1000);
            b.HasIndex(x => new { x.LessonId, x.SortOrder });
            b.ConfigureAuditMetadata();
        });

        modelBuilder.ConfigureOutboxAndInbox(Schema);
        modelBuilder.ConfigureIdempotencyRecords(Schema);
    }
}
