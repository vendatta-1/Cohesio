using System.Security.Claims;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.BuildingBlocks.Infrastructure;
using Cohesio.BuildingBlocks.Infrastructure.Actors;
using Cohesio.BuildingBlocks.Infrastructure.Auditing;
using Cohesio.BuildingBlocks.Infrastructure.DomainEvents;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Cohesio.BuildingBlocks.Infrastructure.Tests;

public sealed class BuildingBlocksInfrastructureTests
{
    private sealed record SampleEvent(Guid Value, DateTimeOffset OccurredOnUtc) : DomainEvent(OccurredOnUtc);

    private sealed class RecordingHandler : IDomainEventHandler<SampleEvent>
    {
        public List<SampleEvent> Received { get; } = [];

        public Task Handle(SampleEvent domainEvent, CancellationToken cancellationToken = default)
        {
            Received.Add(domainEvent);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task DomainEventDispatcher_dispatches_to_typed_handlers()
    {
        var handler = new RecordingHandler();
        var services = new ServiceCollection();
        services.AddSingleton<IDomainEventHandler<SampleEvent>>(handler);
        using var provider = services.BuildServiceProvider();

        var dispatcher = new DomainEventDispatcher(provider);
        var ev = new SampleEvent(Guid.NewGuid(), DateTimeOffset.UtcNow);

        await dispatcher.DispatchAsync([ev]);

        var received = Assert.Single(handler.Received);
        Assert.Equal(ev.Value, received.Value);
    }

    [Fact]
    public void ConfigureBuildingBlockInfrastructure_resolves_all_core_services()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.ConfigureBuildingBlockInfrastructure();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IClock>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IActorContextAccessor>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ICurrentActor>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<AuditingSaveChangesInterceptor>());
    }

    [Fact]
    public void CurrentActor_prefers_scoped_actor_over_http_context_and_falls_back_to_claims()
    {
        var httpActorId = Guid.NewGuid();
        var scopedActorId = Guid.NewGuid();

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [
                    new Claim(ActorClaimTypes.ActorId, httpActorId.ToString()),
                    new Claim(ActorClaimTypes.ActorType, nameof(ActorType.Human)),
                    new Claim(ActorClaimTypes.IdentityContext, nameof(IdentityContext.Platform))
                ],
                authenticationType: "TestAuth"))
        };

        var httpAccessor = new HttpContextAccessor { HttpContext = httpContext };
        var actorContextAccessor = new ActorContextAccessor();
        var currentActor = new CurrentActor(
            NullLogger<CurrentActor>.Instance,
            httpAccessor,
            actorContextAccessor);

        Assert.Equal(httpActorId, currentActor.Actor?.ActorId);

        var systemActor = new ActorReference(scopedActorId, ActorType.System, IdentityContext.Platform);
        using (actorContextAccessor.BeginScope(systemActor))
        {
            Assert.Equal(scopedActorId, currentActor.Actor?.ActorId);
            Assert.Equal(ActorType.System, currentActor.Actor?.ActorType);
        }

        Assert.Equal(httpActorId, currentActor.Actor?.ActorId);
    }
}
