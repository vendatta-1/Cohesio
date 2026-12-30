using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Billing.Domain;
using Cohesio.Billing.Infrastructure.Persistence;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.Catalog.Domain;
using Cohesio.Catalog.Infrastructure.Persistence;
using Cohesio.Offerings.Domain;
using Cohesio.Offerings.Infrastructure.Persistence;
using Cohesio.People.Domain;
using Cohesio.People.Infrastructure.Persistence;
using Cohesio.Tenancy.Domain;
using Cohesio.Tenancy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cohesio.Api.Development;

/// <summary>
/// Idempotent Development-only LMS sample data seeder so React frontends and Scalar users
/// immediately have a working Tenant, Academy, Branch, Billing Plan/Subscription, Instructor,
/// Published Course (Sections + Lessons), Published Offering, and enrollable Cohort on Day 1.
/// </summary>
public sealed class DevelopmentLmsSeeder
{
    private static readonly Guid SystemActorId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid DefaultBranchId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid DefaultCourseId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid DefaultOfferingId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid DefaultCohortId = Guid.Parse("66666666-6666-6666-6666-666666666666");

    /// <summary>Seeds sample Control Plane and Academy LMS records when running in Development.</summary>
    public static async Task SeedAsync(IServiceProvider rootServices, CancellationToken cancellationToken = default)
    {
        using var scope = rootServices.CreateScope();
        var services = scope.ServiceProvider;
        var options = services.GetRequiredService<IOptions<DevelopmentSeedOptions>>().Value;
        var logger = services.GetRequiredService<ILogger<DevelopmentLmsSeeder>>();

        if (!options.Enabled)
            return;

        var now = services.GetRequiredService<IClock>().UtcNow;
        var platformActor = new ActorReference(SystemActorId, ActorType.System, IdentityContext.Platform);
        var academyActor = new ActorReference(SystemActorId, ActorType.System, IdentityContext.Academy, options.DefaultAcademyId);

        try
        {
            await SeedTenancyAsync(services, options, now, platformActor, cancellationToken);
            await SeedBillingAsync(services, options, now, platformActor, cancellationToken);
            var instructorPersonId = await SeedPeopleAsync(services, options, now, academyActor, cancellationToken);
            var publishedVersionId = await SeedCatalogAsync(services, options, now, academyActor, cancellationToken);
            await SeedOfferingsAsync(services, options, publishedVersionId, instructorPersonId, now, academyActor, cancellationToken);

            logger.LogInformation(
                "Development LMS sample seed ready (Tenant={TenantId}, Academy={AcademyId}, Branch={BranchId}, Course={CourseId}, Cohort={CohortId}).",
                options.DefaultTenantId,
                options.DefaultAcademyId,
                DefaultBranchId,
                DefaultCourseId,
                DefaultCohortId);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Development LMS seeding skipped because databases are unavailable or not yet migrated.");
        }
    }

    private static async Task SeedTenancyAsync(
        IServiceProvider services,
        DevelopmentSeedOptions options,
        DateTimeOffset now,
        ActorReference actor,
        CancellationToken ct)
    {
        var db = services.GetRequiredService<TenancyDbContext>();

        if (!await db.Tenants.AnyAsync(t => t.Id == options.DefaultTenantId, ct))
        {
            db.Tenants.Add(Tenant.Create(options.DefaultTenantId, "Cohesio Demo Organization", "Cohesio Demo LLC", "Education", now, actor));
            await db.SaveChangesAsync(ct);
        }

        if (!await db.Academies.AnyAsync(a => a.Id == options.DefaultAcademyId, ct))
        {
            db.Academies.Add(Academy.Create(options.DefaultAcademyId, options.DefaultTenantId, "Cohesio Academy", "Cohesio Demo Academy", now, actor));
            db.DatabaseRegistrations.Add(AcademyDatabaseRegistration.Create(Guid.NewGuid(), options.DefaultAcademyId, "cohesio_academy_dev", "ConnectionStrings:AcademyDefault", now, actor));
            db.AcademyDomains.Add(AcademyDomain.Create(Guid.NewGuid(), options.DefaultAcademyId, "demo.cohesio.local", AcademyDomainType.PlatformManagedSubdomain, isPrimary: true, now, actor));
            await db.SaveChangesAsync(ct);
        }

        if (!await db.Branches.AnyAsync(b => b.Id == DefaultBranchId, ct))
        {
            db.Branches.Add(Branch.Create(DefaultBranchId, options.DefaultAcademyId, "Main Campus", "MAIN", "Online & Main Campus", now, actor));
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedBillingAsync(
        IServiceProvider services,
        DevelopmentSeedOptions options,
        DateTimeOffset now,
        ActorReference actor,
        CancellationToken ct)
    {
        var db = services.GetRequiredService<BillingDbContext>();

        var plan = await db.Plans.FirstOrDefaultAsync(p => p.Code == "pro", ct);
        PlanVersion? version;
        if (plan is null)
        {
            plan = Plan.Create(Guid.NewGuid(), "pro", "Pro Academy Plan", "Ideal for growing multi-branch academies.", now, actor);
            version = PlanVersion.Create(Guid.NewGuid(), plan.Id, 1, 49.00m, "USD", BillingInterval.Monthly, maxAcademies: 10, maxBranchesPerAcademy: 20, maxUsers: 5000, now, actor);
            db.Plans.Add(plan);
            db.PlanVersions.Add(version);
            await db.SaveChangesAsync(ct);
        }
        else
        {
            version = await db.PlanVersions.FirstOrDefaultAsync(v => v.PlanId == plan.Id && v.IsCurrent, ct);
        }

        if (version is not null && !await db.Subscriptions.AnyAsync(s => s.TenantId == options.DefaultTenantId, ct))
        {
            db.Subscriptions.Add(Subscription.Create(Guid.NewGuid(), options.DefaultTenantId, version.Id, version.BillingInterval, now, actor));
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task<Guid> SeedPeopleAsync(
        IServiceProvider services,
        DevelopmentSeedOptions options,
        DateTimeOffset now,
        ActorReference actor,
        CancellationToken ct)
    {
        var db = services.GetRequiredService<PeopleDbContext>();
        var existing = await db.Persons.FirstOrDefaultAsync(p => p.AcademyId == options.DefaultAcademyId && p.Email == "instructor@cohesio.local", ct);
        if (existing is not null)
            return existing.Id;

        var instructor = Person.Create(Guid.NewGuid(), options.DefaultAcademyId, "Dr. Layla", "Hassan", "instructor@cohesio.local", null, null, now, actor);
        var profile = InstructorProfile.Create(Guid.NewGuid(), options.DefaultAcademyId, instructor.Id, "Principal Software Architect", "10+ years teaching TypeScript, React, and .NET systems.", "MSc Computer Science", "React, TypeScript, .NET", now, actor);
        db.Persons.Add(instructor);
        db.InstructorProfiles.Add(profile);
        await db.SaveChangesAsync(ct);
        return instructor.Id;
    }

    private static async Task<Guid> SeedCatalogAsync(
        IServiceProvider services,
        DevelopmentSeedOptions options,
        DateTimeOffset now,
        ActorReference actor,
        CancellationToken ct)
    {
        var db = services.GetRequiredService<CatalogDbContext>();
        var existingCourse = await db.Courses.FirstOrDefaultAsync(c => c.Id == DefaultCourseId, ct);
        if (existingCourse is { ActivePublishedVersionId: not null })
            return existingCourse.ActivePublishedVersionId.Value;

        var category = CourseCategory.Create(
            Guid.NewGuid(),
            options.DefaultAcademyId,
            "Software Engineering",
            "software-engineering",
            "Modern full-stack web & cloud engineering.",
            null,
            1,
            now,
            actor);

        var course = Course.Create(
            DefaultCourseId,
            options.DefaultAcademyId,
            "Full-Stack TypeScript & React",
            "react-101",
            "Build production React frontends backed by Clean Architecture .NET APIs.",
            "Hands-on project course covering authentication, state management, and real REST integration.",
            null,
            category.Id,
            CourseDifficultyLevel.Intermediate,
            "en",
            CourseVisibility.Public,
            now,
            actor);

        var version = CourseVersion.CreateDraft(Guid.NewGuid(), options.DefaultAcademyId, course.Id, 1, "Initial release", now, actor);

        var outcome = LearningOutcome.Create(Guid.NewGuid(), options.DefaultAcademyId, version.Id, "Authenticate React SPAs securely with Cohesio IAM.", 1, now, actor);

        var sec1 = CurriculumSection.Create(Guid.NewGuid(), options.DefaultAcademyId, version.Id, "1. Foundations & Auth", "Connecting React to Cohesio IAM.", 1, now, actor);
        var l1 = CurriculumLesson.Create(Guid.NewGuid(), options.DefaultAcademyId, version.Id, sec1.Id, "Setting up Vite + TypeScript", "Project scaffolding.", 15, true, 1, now, actor);
        var b1 = ContentBlock.Create(Guid.NewGuid(), options.DefaultAcademyId, l1.Id, ContentBlockType.RichText, "Overview", "Bootstrap a React + TypeScript project with Vite and configure API base URLs.", null, 1, now, actor);

        var l2 = CurriculumLesson.Create(Guid.NewGuid(), options.DefaultAcademyId, version.Id, sec1.Id, "JWT & HttpOnly Refresh Cookies", "Secure cookie transport.", 25, false, 2, now, actor);
        var b2 = ContentBlock.Create(Guid.NewGuid(), options.DefaultAcademyId, l2.Id, ContentBlockType.RichText, "Cookie Transport", "Send X-Auth-Transport: cookie with credentials: 'include' for XSS-safe refresh rotation.", null, 1, now, actor);

        var sec2 = CurriculumSection.Create(Guid.NewGuid(), options.DefaultAcademyId, version.Id, "2. Learner Dashboard", "Courses, Cohorts & Progress.", 2, now, actor);
        var l3 = CurriculumLesson.Create(Guid.NewGuid(), options.DefaultAcademyId, version.Id, sec2.Id, "Enrolling & Tracking Lesson Progress", "Driving learner progress.", 20, false, 1, now, actor);
        var b3 = ContentBlock.Create(Guid.NewGuid(), options.DefaultAcademyId, l3.Id, ContentBlockType.RichText, "Learning API", "Call /enrollments and /lessons/{lessonId}/progress to drive the learner progress bar.", null, 1, now, actor);

        version.Publish(sectionCount: 2, lessonCount: 3, now, actor);
        course.MarkPublished(version.Id, now, actor);

        db.CourseCategories.Add(category);
        db.Courses.Add(course);
        db.CourseVersions.Add(version);
        db.LearningOutcomes.Add(outcome);
        db.CurriculumSections.AddRange(sec1, sec2);
        db.CurriculumLessons.AddRange(l1, l2, l3);
        db.ContentBlocks.AddRange(b1, b2, b3);
        await db.SaveChangesAsync(ct);

        return version.Id;
    }

    private static async Task SeedOfferingsAsync(
        IServiceProvider services,
        DevelopmentSeedOptions options,
        Guid publishedVersionId,
        Guid instructorPersonId,
        DateTimeOffset now,
        ActorReference actor,
        CancellationToken ct)
    {
        var db = services.GetRequiredService<OfferingsDbContext>();

        if (!await db.BranchCourseAvailabilities.AnyAsync(a => a.AcademyId == options.DefaultAcademyId && a.BranchId == DefaultBranchId && a.CourseId == DefaultCourseId, ct))
        {
            db.BranchCourseAvailabilities.Add(BranchCourseAvailability.Request(Guid.NewGuid(), options.DefaultAcademyId, DefaultBranchId, DefaultCourseId, "Auto-approved for demo seed.", autoApprove: true, now, actor));
        }

        if (!await db.CourseOfferings.AnyAsync(o => o.Id == DefaultOfferingId, ct))
        {
            var offering = CourseOffering.Create(DefaultOfferingId, options.DefaultAcademyId, DefaultBranchId, DefaultCourseId, publishedVersionId, "Full-Stack React — Q1 2027", OfferingDeliveryMode.Hybrid, 199.00m, "USD", capacityLimit: 50, now, actor);
            offering.Publish(now, actor);
            db.CourseOfferings.Add(offering);
            db.InstructorAssignments.Add(OfferingInstructorAssignment.Assign(Guid.NewGuid(), options.DefaultAcademyId, offering.Id, instructorPersonId, "Lead Instructor", now, actor));
        }

        if (!await db.Cohorts.AnyAsync(c => c.Id == DefaultCohortId, ct))
        {
            var cohort = Cohort.Create(DefaultCohortId, options.DefaultAcademyId, DefaultBranchId, DefaultOfferingId, "Cohort A (Evening)", now.AddDays(7), now.AddDays(67), capacityLimit: 25, "UTC", now, actor);
            cohort.Publish(now, actor);
            db.Cohorts.Add(cohort);
            db.ScheduledSessions.Add(ScheduledSession.Create(Guid.NewGuid(), options.DefaultAcademyId, cohort.Id, "Kickoff & Architecture Orientation", now.AddDays(7), now.AddDays(7).AddHours(2), "https://meet.cohesio.local/react-kickoff", "Online", now, actor));
        }

        await db.SaveChangesAsync(ct);
    }
}
