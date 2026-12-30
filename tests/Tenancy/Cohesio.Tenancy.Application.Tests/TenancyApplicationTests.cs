using System;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Actors;
using Cohesio.Tenancy.Application.Tenants;
using Cohesio.Tenancy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Cohesio.Tenancy.Application.Tests;

/// <summary>Application-layer tests for Tenancy CQRS handlers and FluentValidation validators.</summary>
public sealed class TenancyApplicationTests
{
    [Fact]
    public void CreateTenantCommandValidator_rejects_empty_name()
    {
        var validator = new CreateTenantCommandValidator();
        var invalid = validator.Validate(new CreateTenantCommand("", null, null));
        var valid = validator.Validate(new CreateTenantCommand("Valid Org", "Valid LLC", "Education"));

        Assert.False(invalid.IsValid);
        Assert.True(valid.IsValid);
    }

    [Fact]
    public async Task CreateTenant_and_Suspend_Reactivate_handlers_enforce_uniqueness_and_lifecycle()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.ConfigureBuildingBlockInfrastructure();
        services.AddDbContext<TenancyDbContext>(o => o.UseInMemoryDatabase($"tenancy-app-{Guid.NewGuid():N}"));
        services.AddTenancyApplication();
        services.AddScoped<Cohesio.Tenancy.Application.Abstractions.ITenancyRepository, TenancyRepository>();
        services.AddScoped<Cohesio.Tenancy.Application.Abstractions.ITenancyUnitOfWork, TenancyUnitOfWork>();

        await using var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IActorContextAccessor>();
        using var actorScope = accessor.BeginScope(new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform));

        var sender = scope.ServiceProvider.GetRequiredService<MediatR.ISender>();
        var created = await sender.Send(new CreateTenantCommand("Alpha Org", "Alpha LLC", "Edu"));
        Assert.True(created.IsSuccess);

        var duplicate = await sender.Send(new CreateTenantCommand("alpha org", null, null));
        Assert.True(duplicate.IsFailure);

        Assert.True((await sender.Send(new SuspendTenantCommand(created.Value))).IsSuccess);
        Assert.True((await sender.Send(new ReactivateTenantCommand(created.Value))).IsSuccess);
    }
}
