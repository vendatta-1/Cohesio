using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Inbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.People.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.People.Infrastructure.Persistence;

/// <summary>EF Core DbContext for the Academy-scoped People module (<c>people</c> schema).</summary>
public sealed class PeopleDbContext(DbContextOptions<PeopleDbContext> options) : DbContext(options)
{
    public const string Schema = "people";

    public DbSet<Person> Persons => Set<Person>();
    public DbSet<PersonAccountAssociation> PersonAccountAssociations => Set<PersonAccountAssociation>();
    public DbSet<StudentProfile> StudentProfiles => Set<StudentProfile>();
    public DbSet<InstructorProfile> InstructorProfiles => Set<InstructorProfile>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Person>(b =>
        {
            b.ToTable("persons", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.FirstName).HasMaxLength(120).IsRequired();
            b.Property(x => x.LastName).HasMaxLength(120).IsRequired();
            b.Property(x => x.Email).HasMaxLength(256).IsRequired();
            b.Property(x => x.Phone).HasMaxLength(40);
            b.Property(x => x.AvatarUrl).HasMaxLength(500);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            b.Property(x => x.ConcurrencyVersion).IsConcurrencyToken();
            b.HasIndex(x => new { x.AcademyId, x.Email });
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<PersonAccountAssociation>(b =>
        {
            b.ToTable("person_account_associations", Schema);
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.AcademyId, x.PersonId }).IsUnique();
            b.HasIndex(x => new { x.AcademyId, x.AcademyAccountId }).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<StudentProfile>(b =>
        {
            b.ToTable("student_profiles", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.EducationLevel).HasMaxLength(120);
            b.Property(x => x.Bio).HasMaxLength(2000);
            b.HasIndex(x => x.PersonId).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.Entity<InstructorProfile>(b =>
        {
            b.ToTable("instructor_profiles", Schema);
            b.HasKey(x => x.Id);
            b.Property(x => x.Headline).HasMaxLength(200);
            b.Property(x => x.Biography).HasMaxLength(4000);
            b.Property(x => x.Qualifications).HasMaxLength(2000);
            b.Property(x => x.AreasOfExpertise).HasMaxLength(1000);
            b.HasIndex(x => x.PersonId).IsUnique();
            b.ConfigureAuditMetadata();
        });

        modelBuilder.ConfigureOutboxAndInbox(Schema);
        modelBuilder.ConfigureIdempotencyRecords(Schema);
    }
}
