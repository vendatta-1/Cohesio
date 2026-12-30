using System;
using System.Linq;
using System.Threading.Tasks;
using Cohesio.Billing.Application;
using Cohesio.Billing.Application.Abstractions;
using Cohesio.Billing.Application.Plans;
using Cohesio.Billing.Application.Subscriptions;
using Cohesio.Billing.Domain;
using Cohesio.Billing.Infrastructure.Persistence;
using Cohesio.Billing.Infrastructure.Services;
using Cohesio.Billing.Presentation;
using Cohesio.BuildingBlocks.Application;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.Catalog.Application;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Application.Categories;
using Cohesio.Catalog.Application.Courses;
using Cohesio.Catalog.Application.Dtos;
using Cohesio.Catalog.Application.Public;
using Cohesio.Catalog.Application.Versions;
using Cohesio.Catalog.Domain;
using Cohesio.Catalog.Infrastructure.Persistence;
using Cohesio.Catalog.Infrastructure.Services;
using Cohesio.Catalog.Presentation;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.Learning.Application;
using Cohesio.Learning.Application.Abstractions;
using Cohesio.Learning.Application.Enrollments;
using Cohesio.Learning.Application.Progress;
using Cohesio.Learning.Domain;
using Cohesio.Learning.Infrastructure.Persistence;
using Cohesio.Learning.Presentation;
using Cohesio.Offerings.Application;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Application.Availability;
using Cohesio.Offerings.Application.Cohorts;
using Cohesio.Offerings.Application.CourseOfferings;
using Cohesio.Offerings.Application.Instructors;
using Cohesio.Offerings.Application.Public;
using Cohesio.Offerings.Domain;
using Cohesio.Offerings.Infrastructure.Persistence;
using Cohesio.Offerings.Infrastructure.Services;
using Cohesio.Offerings.Presentation;
using Cohesio.People.Application;
using Cohesio.People.Application.Abstractions;
using Cohesio.People.Application.Persons;
using Cohesio.People.Application.Profiles;
using Cohesio.People.Application.Self;
using Cohesio.People.Infrastructure.Persistence;
using Cohesio.People.Infrastructure.Services;
using Cohesio.People.Presentation;
using Cohesio.Tenancy.Application;
using Cohesio.Tenancy.Application.Academies;
using Cohesio.Tenancy.Application.Abstractions;
using Cohesio.Tenancy.Application.Branches;
using Cohesio.Tenancy.Application.Tenants;
using Cohesio.Tenancy.Infrastructure.Persistence;
using Cohesio.Tenancy.Infrastructure.Services;
using Cohesio.Tenancy.Presentation;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Cohesio.Modules.Tests;

/// <summary>
/// End-to-end tests covering all six standalone 4-layer Clean Architecture modules
/// (Tenancy, Billing, People, Catalog, Offerings, Learning) via MediatR <see cref="ISender"/>,
/// cross-module contracts, Clean Architecture boundary isolation, and Minimal API route registration.
/// </summary>
public sealed class EndToEndModulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

    private static (ServiceProvider Provider, TestCurrentActor CurrentActor) BuildModulesServiceProvider()
    {
        var services = new ServiceCollection();
        var currentActor = new TestCurrentActor();

        services.AddLogging();
        services.AddBuildingBlocksApplication(
            _ => { },
            typeof(Cohesio.Tenancy.Application.DependencyInjection).Assembly,
            typeof(Cohesio.Billing.Application.DependencyInjection).Assembly,
            typeof(Cohesio.People.Application.DependencyInjection).Assembly,
            typeof(Cohesio.Catalog.Application.DependencyInjection).Assembly,
            typeof(Cohesio.Offerings.Application.DependencyInjection).Assembly,
            typeof(Cohesio.Learning.Application.DependencyInjection).Assembly);
        services.ConfigureBuildingBlockInfrastructure();
        services.AddSingleton<ICurrentActor>(currentActor);

        var runId = Guid.NewGuid().ToString("N");

        services.AddDbContext<TenancyDbContext>(o => o.UseInMemoryDatabase($"tenancy-{runId}"));
        services.AddDbContext<BillingDbContext>(o => o.UseInMemoryDatabase($"billing-{runId}"));
        services.AddDbContext<PeopleDbContext>(o => o.UseInMemoryDatabase($"people-{runId}"));
        services.AddDbContext<CatalogDbContext>(o => o.UseInMemoryDatabase($"catalog-{runId}"));
        services.AddDbContext<OfferingsDbContext>(o => o.UseInMemoryDatabase($"offerings-{runId}"));
        services.AddDbContext<LearningDbContext>(o => o.UseInMemoryDatabase($"learning-{runId}"));

        services.AddTenancyApplication();
        services.AddScoped<ITenancyRepository, TenancyRepository>();
        services.AddScoped<ITenancyUnitOfWork, TenancyUnitOfWork>();
        services.AddScoped<IAcademyBranchValidator, TenancyAcademyBranchValidator>();

        services.AddBillingApplication();
        services.AddScoped<IBillingRepository, BillingRepository>();
        services.AddScoped<IBillingUnitOfWork, BillingUnitOfWork>();
        services.AddScoped<ITenantEntitlementChecker, TenantEntitlementChecker>();

        services.AddPeopleApplication();
        services.AddScoped<IPeopleRepository, PeopleRepository>();
        services.AddScoped<IPeopleUnitOfWork, PeopleUnitOfWork>();
        services.AddScoped<IPeopleInstructorChecker, PeopleInstructorChecker>();

        services.AddCatalogApplication();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<ICatalogUnitOfWork, CatalogUnitOfWork>();
        services.AddScoped<ICatalogVersionReader, CatalogVersionReader>();

        services.AddOfferingsApplication();
        services.AddScoped<IOfferingsRepository, OfferingsRepository>();
        services.AddScoped<IOfferingsUnitOfWork, OfferingsUnitOfWork>();
        services.AddScoped<IOfferingCohortReader, OfferingCohortReader>();

        services.AddLearningApplication();
        services.AddScoped<ILearningRepository, LearningRepository>();
        services.AddScoped<ILearningUnitOfWork, LearningUnitOfWork>();

        return (services.BuildServiceProvider(), currentActor);
    }

    [Fact]
    public async Task Full_CQRS_lifecycle_across_all_six_standalone_modules_succeeds()
    {
        var (provider, currentActor) = BuildModulesServiceProvider();
        await using (provider)
        {
            using var scope = provider.CreateScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            // 1. Platform actor: Create Plan + Publish Version + Create Tenant
            currentActor.Actor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform);

            var planResult = await sender.Send(new CreatePlanCommand("starter", "Starter", "Starter Plan", 19m, "USD", BillingInterval.Monthly, MaxAcademies: 1, MaxBranchesPerAcademy: 2, MaxUsers: 100));
            Assert.True(planResult.IsSuccess);

            var planVersionResult = await sender.Send(new PublishPlanVersionCommand(
                planResult.Value, 29m, "USD", BillingInterval.Monthly, MaxAcademies: 1, MaxBranchesPerAcademy: 2, MaxUsers: 100));
            Assert.True(planVersionResult.IsSuccess);

            var tenantResult = await sender.Send(new CreateTenantCommand("Acme Learning", "Acme LLC", "Academy"));
            Assert.True(tenantResult.IsSuccess);
            var tenantId = tenantResult.Value;

            // 2. Tenant actor: Subscribe to Plan -> Create Academy -> Create Branch -> Entitlement limit blocks 2nd Academy
            currentActor.Actor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Tenant, tenantId);

            var subResult = await sender.Send(new SubscribeTenantCommand(planVersionResult.Value, StartAsTrial: false));
            Assert.True(subResult.IsSuccess);

            var academyResult = await sender.Send(new CreateAcademyCommand(tenantId, "Acme Tech", "Acme Tech Academy", "acme.cohesio.local"));
            Assert.True(academyResult.IsSuccess);
            var academyId = academyResult.Value;

            // Plan MaxAcademies = 1 -> second academy rejected by ITenantEntitlementChecker!
            var secondAcademy = await sender.Send(new CreateAcademyCommand(tenantId, "Second Academy", "Second", null));
            Assert.True(secondAcademy.IsFailure);

            var branchResult = await sender.Send(new CreateBranchCommand(academyId, "Downtown", "DT", "Cairo"));
            Assert.True(branchResult.IsSuccess);
            var branchId = branchResult.Value;

            // 3. Academy staff actor: Create Instructor Person + InstructorProfile
            currentActor.Actor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId);

            var instructorPersonResult = await sender.Send(new CreatePersonCommand(academyId, "Sara", "Ali", "sara@academy.edu", null, null));
            Assert.True(instructorPersonResult.IsSuccess);
            var instructorPersonId = instructorPersonResult.Value;

            var instructorProfileResult = await sender.Send(new UpsertInstructorProfileCommand(academyId, instructorPersonId, "Lead Dev", "Bio", "PhD", "React"));
            Assert.True(instructorProfileResult.IsSuccess);

            // 4. Catalog: Category -> Course -> Update Draft Curriculum -> Publish -> Immutable Check
            var categoryResult = await sender.Send(new CreateCategoryCommand(academyId, "Frontend", "frontend", "React & TS", null, 1));
            Assert.True(categoryResult.IsSuccess);

            var courseResult = await sender.Send(new CreateCourseCommand(
                academyId, "Intro to React", "intro-to-react", "Summary", "Desc", null, categoryResult.Value,
                CourseDifficultyLevel.Beginner, "en", CourseVisibility.Public));
            Assert.True(courseResult.IsSuccess);
            var courseId = courseResult.Value;

            var courseDetail = await sender.Send(new GetCourseByIdQuery(academyId, courseId));
            Assert.True(courseDetail.IsSuccess);
            var versionId = courseDetail.Value.Versions.Single().Id;

            // Empty draft cannot publish
            var emptyPublish = await sender.Send(new PublishCourseVersionCommand(academyId, courseId, versionId));
            Assert.True(emptyPublish.IsFailure);

            // Author syllabus on draft
            var updateDraft = await sender.Send(new UpdateDraftCurriculumCommand(
                academyId,
                courseId,
                versionId,
                ["Build React UIs"],
                [new DraftSectionInput("Week 1", "Core", [
                    new DraftLessonInput("Components", "Intro", 15, true, [new DraftContentBlockInput(ContentBlockType.RichText, "Notes", "Hello React", null)]),
                    new DraftLessonInput("Hooks", "State", 20, false, null)
                ])]));
            Assert.True(updateDraft.IsSuccess);

            var publishResult = await sender.Send(new PublishCourseVersionCommand(academyId, courseId, versionId));
            Assert.True(publishResult.IsSuccess);

            // Published version is immutable
            var mutatePublished = await sender.Send(new UpdateDraftCurriculumCommand(academyId, courseId, versionId, [], []));
            Assert.True(mutatePublished.IsFailure);

            // Public storefront query exposes published syllabus
            var publicDetail = await sender.Send(new GetPublicCourseDetailQuery(academyId, "intro-to-react"));
            Assert.True(publicDetail.IsSuccess);
            var lessonIds = publicDetail.Value.Sections.SelectMany(s => s.Lessons).Select(l => l.Id).ToList();
            Assert.Equal(2, lessonIds.Count);

            // 5. Offerings: Branch Availability -> CourseOffering -> Publish -> Instructor -> Cohort -> Publish
            var availability = await sender.Send(new RequestBranchAvailabilityCommand(academyId, branchId, courseId, "Approved", AutoApprove: true));
            Assert.True(availability.IsSuccess);

            var offeringResult = await sender.Send(new CreateCourseOfferingCommand(
                academyId, branchId, courseId, versionId, "React Fall 2027", OfferingDeliveryMode.LiveOnline, 99m, "USD", CapacityLimit: 10));
            Assert.True(offeringResult.IsSuccess);
            var offeringId = offeringResult.Value;

            Assert.True((await sender.Send(new PublishCourseOfferingCommand(academyId, offeringId))).IsSuccess);
            Assert.True((await sender.Send(new AssignOfferingInstructorCommand(academyId, offeringId, instructorPersonId, "Lead"))).IsSuccess);

            var cohortResult = await sender.Send(new CreateCohortCommand(academyId, offeringId, "Cohort A", Now.AddDays(1), Now.AddDays(30), CapacityLimit: 2, "UTC"));
            Assert.True(cohortResult.IsSuccess);
            var cohortId = cohortResult.Value;

            Assert.True((await sender.Send(new PublishCohortCommand(academyId, cohortId))).IsSuccess);

            var publicOfferings = await sender.Send(new ListPublicOfferingsQuery(academyId));
            Assert.True(publicOfferings.IsSuccess);
            Assert.Single(publicOfferings.Value);
            Assert.Single(publicOfferings.Value[0].Cohorts);

            // 6. Learning: Learner self-service profile -> Enroll -> Update both lessons -> Auto-Complete at 100%
            var studentAccountId = Guid.NewGuid();
            currentActor.Actor = new ActorReference(studentAccountId, ActorType.Human, IdentityContext.Academy, academyId);

            var myProfile = await sender.Send(new UpsertMyAcademyProfileCommand(academyId, "Omar", "Nabil", "omar@student.edu", null, null, "BSc", "Excited to learn!"));
            Assert.True(myProfile.IsSuccess);

            var enrollResult = await sender.Send(new EnrollInCohortCommand(academyId, cohortId, myProfile.Value.Id));
            Assert.True(enrollResult.IsSuccess);
            var enrollmentId = enrollResult.Value;

            var p1 = await sender.Send(new UpdateLessonProgressCommand(academyId, enrollmentId, lessonIds[0], LessonProgressStatus.Completed, 900));
            Assert.True(p1.IsSuccess);
            Assert.Equal(50m, p1.Value.ProgressPercentage);
            Assert.Equal(EnrollmentStatus.Active, p1.Value.EnrollmentStatus);

            var p2 = await sender.Send(new UpdateLessonProgressCommand(academyId, enrollmentId, lessonIds[1], LessonProgressStatus.Completed, 1200));
            Assert.True(p2.IsSuccess);
            Assert.Equal(100m, p2.Value.ProgressPercentage);
            Assert.Equal(EnrollmentStatus.Completed, p2.Value.EnrollmentStatus);

            var progress = await sender.Send(new GetEnrollmentProgressQuery(academyId, enrollmentId));
            Assert.True(progress.IsSuccess);
            Assert.Equal(2, progress.Value.CompletedLessons);
        }
    }

    [Fact]
    public void Presentation_assemblies_never_reference_Infrastructure_assemblies()
    {
        var presentationAssemblies = new[]
        {
            typeof(TenancyEndpoints).Assembly,
            typeof(BillingEndpoints).Assembly,
            typeof(PeopleEndpoints).Assembly,
            typeof(CatalogEndpoints).Assembly,
            typeof(OfferingsEndpoints).Assembly,
            typeof(LearningEndpoints).Assembly
        };

        foreach (var assembly in presentationAssemblies)
        {
            var referencedNames = assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty).ToList();
            Assert.DoesNotContain(referencedNames, name => name.EndsWith(".Infrastructure", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void All_six_module_endpoint_groups_map_cleanly_on_minimal_api()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateScopes = true;
            options.ValidateOnBuild = true;
        });
        builder.Services.AddSingleton<ISender, NoOpSender>();
        using var app = builder.Build();

        app.MapTenancyEndpoints();
        app.MapBillingEndpoints();
        app.MapPeopleEndpoints();
        app.MapCatalogEndpoints();
        app.MapOfferingsEndpoints();
        app.MapLearningEndpoints();

        var routes = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(e => e.RoutePattern.RawText ?? string.Empty)
            .ToList();

        Assert.Contains(routes, r => r == "/api/v1/public/academies/resolve");
        Assert.Contains(routes, r => r == "/api/platform/v1/tenants/");
        Assert.Contains(routes, r => r == "/api/v1/public/plans");
        Assert.Contains(routes, r => r == "/api/v1/tenant/billing/subscribe");
        Assert.Contains(routes, r => r == "/api/v1/academy/people/academies/{academyId:guid}/me");
        Assert.Contains(routes, r => r == "/api/v1/public/academies/{academyId:guid}/courses/");
        Assert.Contains(routes, r => r == "/api/v1/public/academies/{academyId:guid}/offerings");
        Assert.Contains(routes, r => r == "/api/v1/academy/learning/academies/{academyId:guid}/enrollments");
    }
}
