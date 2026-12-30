using System;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Actors;
using Cohesio.People.Application.Abstractions;
using Cohesio.People.Application.Associations;
using Cohesio.People.Application.Persons;
using Cohesio.People.Application.Self;
using Cohesio.People.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Cohesio.People.Application.Tests;

/// <summary>Application-layer tests for People CQRS handlers and FluentValidation validators.</summary>
public sealed class PeopleApplicationTests
{
    [Fact]
    public void CreatePersonCommandValidator_validates_email_and_required_fields()
    {
        var validator = new CreatePersonCommandValidator();
        Assert.False(validator.Validate(new CreatePersonCommand(Guid.NewGuid(), "", "Doe", "not-an-email", null, null)).IsValid);
        Assert.True(validator.Validate(new CreatePersonCommand(Guid.NewGuid(), "Jane", "Doe", "jane@academy.edu", null, null)).IsValid);
    }

    [Fact]
    public async Task Self_service_profile_creates_person_association_and_student_profile_and_blocks_duplicate_link()
    {
        var academyId = Guid.NewGuid();
        var accountId = Guid.NewGuid();

        var services = new ServiceCollection();
        services.AddLogging();
        services.ConfigureBuildingBlockInfrastructure();
        services.AddDbContext<PeopleDbContext>(o => o.UseInMemoryDatabase($"people-app-{Guid.NewGuid():N}"));
        services.AddPeopleApplication();
        services.AddScoped<IPeopleRepository, PeopleRepository>();
        services.AddScoped<IPeopleUnitOfWork, PeopleUnitOfWork>();

        await using var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IActorContextAccessor>();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        using var actorScope = accessor.BeginScope(new ActorReference(accountId, ActorType.Human, IdentityContext.Academy, academyId));

        var upserted = await sender.Send(new UpsertMyAcademyProfileCommand(academyId, "Omar", "Nabil", "omar@edu.io", null, null, "BSc", "Learner"));
        Assert.True(upserted.IsSuccess);

        var me = await sender.Send(new GetMyAcademyProfileQuery(academyId));
        Assert.True(me.IsSuccess);
        Assert.True(me.Value.HasProfile);
        Assert.Equal("BSc", me.Value.StudentEducationLevel);

        // Duplicate 1:1 association rejected
        var dup = await sender.Send(new LinkPersonToAccountCommand(academyId, upserted.Value.Id, accountId));
        Assert.True(dup.IsFailure);
    }
}
