using System;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Application.Abstractions.Email;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Inbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Infrastructure.Actors;
using Cohesio.BuildingBlocks.Infrastructure.Auditing;
using Cohesio.BuildingBlocks.Infrastructure.DomainEvents;
using Cohesio.BuildingBlocks.Infrastructure.Email;
using Cohesio.BuildingBlocks.Infrastructure.Idempotency;
using Cohesio.BuildingBlocks.Infrastructure.Inbox;
using Cohesio.BuildingBlocks.Infrastructure.Outbox;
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

    /// <summary>
    /// Registers an Entity Framework-backed <see cref="IIdempotencyStore"/> keyed by <see cref="IdempotencyScope"/>
    /// so multi-context hosts (Platform, Tenant, Academy) route idempotency records to their own isolated DbContexts.
    /// </summary>
    public static IServiceCollection AddKeyedIdempotencyStore<TContext>(
        this IServiceCollection services,
        IdempotencyScope scope)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddKeyedScoped<IIdempotencyStore, IdempotencyStore<TContext>>(scope);

        return services;
    }

    /// <summary>
    /// Registers module-owned Outbox writer, Outbox batch processor, optional background Outbox polling worker,
    /// and Inbox deduplication store for <typeparamref name="TContext"/>.
    /// </summary>
    public static IServiceCollection AddOutboxAndInbox<TContext>(
        this IServiceCollection services,
        Action<OutboxDispatchOptions>? configureOptions = null,
        bool registerBackgroundWorker = true)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);

        if (configureOptions is not null)
            services.Configure(configureOptions);

        services.AddScoped<EfOutboxWriter<TContext>>();
        services.AddScoped<EfInboxStore<TContext>>();
        services.AddScoped<OutboxProcessorService<TContext>>();

        if (registerBackgroundWorker)
            services.AddHostedService<OutboxBackgroundWorker<TContext>>();

        return services;
    }

    /// <summary>Registers the transactional SMTP <see cref="IEmailSender"/> configured by <paramref name="configureOptions"/>.</summary>
    public static IServiceCollection AddSmtpEmailSender(
        this IServiceCollection services,
        Action<SmtpEmailOptions> configureOptions)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configureOptions);

        services.Configure(configureOptions);
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        return services;
    }
}
