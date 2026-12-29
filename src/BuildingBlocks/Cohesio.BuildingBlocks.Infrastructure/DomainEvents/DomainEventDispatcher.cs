using System.Collections.Concurrent;
using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.BuildingBlocks.Infrastructure.DomainEvents;

/// <summary>
/// Dispatches domain events to their registered application-layer handlers.
/// </summary>
public sealed class DomainEventDispatcher(IServiceProvider serviceProvider) : IDomainEventDispatcher
{
    private static readonly ConcurrentDictionary<Type, IDomainEventInvoker> Invokers = new();

    /// <summary>Dispatches each event to the handlers registered for its concrete event type.</summary>
    public async Task DispatchAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvents);

        foreach (var domainEvent in domainEvents)
        {
            ArgumentNullException.ThrowIfNull(domainEvent);

            var invoker = Invokers.GetOrAdd(
                domainEvent.GetType(),
                static eventType => (IDomainEventInvoker)Activator.CreateInstance(
                    typeof(DomainEventInvoker<>).MakeGenericType(eventType))!);

            await invoker.InvokeAsync(serviceProvider, domainEvent, cancellationToken);
        }
    }

    private interface IDomainEventInvoker
    {
        Task InvokeAsync(IServiceProvider serviceProvider, IDomainEvent domainEvent, CancellationToken cancellationToken);
    }

    private sealed class DomainEventInvoker<TDomainEvent> : IDomainEventInvoker
        where TDomainEvent : IDomainEvent
    {
        public async Task InvokeAsync(
            IServiceProvider serviceProvider,
            IDomainEvent domainEvent,
            CancellationToken cancellationToken)
        {
            var handlers = serviceProvider.GetServices<IDomainEventHandler<TDomainEvent>>();
            var typedEvent = (TDomainEvent)domainEvent;

            foreach (var handler in handlers)
            {
                await handler.Handle(typedEvent, cancellationToken);
            }
        }
    }
}
