using System;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Actors;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.Offerings.Application.Abstractions;
using Cohesio.Offerings.Application.Availability;
using Cohesio.Offerings.Application.CourseOfferings;
using Cohesio.Offerings.Domain;
using Cohesio.Offerings.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Cohesio.Offerings.Application.Tests;

/// <summary>Application-layer tests for Offerings CQRS handlers and governance rules.</summary>
public sealed class OfferingsApplicationTests
{
    [Fact]
    public async Task CreateCourseOffering_requires_approved_branch_availability_and_published_version()
    {
        var academyId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var publishedVersionId = Guid.NewGuid();

        var services = new ServiceCollection();
        services.AddLogging();
        services.ConfigureBuildingBlockInfrastructure();
        services.AddDbContext<OfferingsDbContext>(o => o.UseInMemoryDatabase($"offerings-app-{Guid.NewGuid():N}"));
        services.AddOfferingsApplication();
        services.AddScoped<IOfferingsRepository, OfferingsRepository>();
        services.AddScoped<IOfferingsUnitOfWork, OfferingsUnitOfWork>();
        services.AddSingleton<IAcademyBranchValidator>(new StubAcademyBranchValidator(academyId, branchId));
        services.AddSingleton<ICatalogVersionReader>(new StubCatalogVersionReader(publishedVersionId));

        await using var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IActorContextAccessor>();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        using var actorScope = accessor.BeginScope(new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId));

        // Blocked before branch availability is approved
        var blocked = await sender.Send(new CreateCourseOfferingCommand(academyId, branchId, courseId, publishedVersionId, "Fall", OfferingDeliveryMode.LiveOnline, 50m, "USD", 20));
        Assert.True(blocked.IsFailure);

        // Request + approve availability
        var req = await sender.Send(new RequestBranchAvailabilityCommand(academyId, branchId, courseId, "Please approve", AutoApprove: false));
        Assert.True(req.IsSuccess);
        Assert.True((await sender.Send(new ApproveBranchAvailabilityCommand(academyId, req.Value, "Approved"))).IsSuccess);

        // Unpublished version rejected
        var badVersion = await sender.Send(new CreateCourseOfferingCommand(academyId, branchId, courseId, Guid.NewGuid(), "Fall", OfferingDeliveryMode.LiveOnline, 50m, "USD", 20));
        Assert.True(badVersion.IsFailure);

        // Approved branch + published version succeeds
        var created = await sender.Send(new CreateCourseOfferingCommand(academyId, branchId, courseId, publishedVersionId, "Fall", OfferingDeliveryMode.LiveOnline, 50m, "USD", 20));
        Assert.True(created.IsSuccess);
    }
}
