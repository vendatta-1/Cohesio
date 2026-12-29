using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Infrastructure.Actors;
using Cohesio.BuildingBlocks.Infrastructure.Auditing;
using Cohesio.BuildingBlocks.Infrastructure.DomainEvents;
using Cohesio.BuildingBlocks.Infrastructure.Idempotency;
using Cohesio.BuildingBlocks.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.BuildingBlocks.Infrastructure;

/// <summary>
/// Provides dependency-injection registrations for the Cohesio building-block infrastructure.
/// </summary>
public static class DependencyInjection
{
    /// <summary>Registers the default actor, clock, domain event dispatcher, and auditing infrastructure services.</summary>
    public static IServiceCollection ConfigureBuildingBlockInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddHttpContextAccessor();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IActorContextAccessor, ActorContextAccessor>();
        services.AddScoped<ICurrentActor, CurrentActor>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddScoped<AuditingSaveChangesInterceptor>();

        return services;
    }

    /// <summary>Registers an Entity Framework-backed idempotency store for the specified context.</summary>
    public static IServiceCollection AddIdempotencyStore<TContext>(
        this IServiceCollection services)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IIdempotencyStore, IdempotencyStore<TContext>>();

        return services;
    }
}
