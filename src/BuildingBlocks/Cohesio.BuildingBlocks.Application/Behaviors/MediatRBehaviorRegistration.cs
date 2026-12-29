using System;
using System.Linq;
using System.Reflection;
using Cohesio.BuildingBlocks.Application.Results;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.BuildingBlocks.Application.Behaviors;

/// <summary>
/// Registers closed <see cref="IPipelineBehavior{TRequest, TResponse}"/> instances for
/// <see cref="LoggingBehavior{TRequest}"/>, <see cref="PerformanceBehavior{TRequest}"/>,
/// <see cref="ValidationBehavior{TRequest}"/>, and their generic <c>Result&lt;T&gt;</c> counterparts
/// across all MediatR requests discovered in the supplied module assemblies.
/// </summary>
public static class MediatRBehaviorRegistration
{
    /// <summary>
    /// Scans <paramref name="assemblies"/> for concrete <see cref="IRequest{TResponse}"/> types returning
    /// <see cref="Result"/> or <see cref="Result{TValue}"/> and registers the BuildingBlocks pipeline behaviors.
    /// </summary>
    public static IServiceCollection AddBuildingBlocksPipelineBehaviors(
        this IServiceCollection services,
        params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assemblies);

        foreach (var assembly in assemblies.Distinct())
        {
            var requestTypes = assembly
                .GetTypes()
                .Where(t => t is { IsAbstract: false, IsInterface: false, IsGenericTypeDefinition: false });

            foreach (var requestType in requestTypes)
            {
                var requestInterface = requestType
                    .GetInterfaces()
                    .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IRequest<>));

                if (requestInterface is null)
                    continue;

                var responseType = requestInterface.GetGenericArguments()[0];

                if (responseType == typeof(Result))
                {
                    var serviceType = typeof(IPipelineBehavior<,>).MakeGenericType(requestType, typeof(Result));
                    services.AddTransient(serviceType, typeof(LoggingBehavior<>).MakeGenericType(requestType));
                    services.AddTransient(serviceType, typeof(PerformanceBehavior<>).MakeGenericType(requestType));
                    services.AddTransient(serviceType, typeof(ValidationBehavior<>).MakeGenericType(requestType));
                }
                else if (responseType.IsGenericType && responseType.GetGenericTypeDefinition() == typeof(Result<>))
                {
                    var valueType = responseType.GetGenericArguments()[0];
                    var serviceType = typeof(IPipelineBehavior<,>).MakeGenericType(requestType, responseType);
                    services.AddTransient(serviceType, typeof(LoggingBehavior<,>).MakeGenericType(requestType, valueType));
                    services.AddTransient(serviceType, typeof(PerformanceBehavior<,>).MakeGenericType(requestType, valueType));
                    services.AddTransient(serviceType, typeof(ValidationBehavior<,>).MakeGenericType(requestType, valueType));
                }
            }
        }

        return services;
    }
}
