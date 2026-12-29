using System;
using System.Reflection;
using Cohesio.BuildingBlocks.Application.Abstractions.Pagination;
using Cohesio.BuildingBlocks.Application.Behaviors;
using Cohesio.BuildingBlocks.Application.Validators;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.BuildingBlocks.Application;

/// <summary>
/// Dependency-injection entry point for <c>Cohesio.BuildingBlocks.Application</c>,
/// registering shared validators, <see cref="PerformanceOptions"/>, and MediatR pipeline behaviors
/// for all supplied module Application assemblies.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers BuildingBlocks Application services (shared validators, performance thresholds,
    /// and closed MediatR Logging/Performance/Validation behaviors for <paramref name="moduleApplicationAssemblies"/>).
    /// </summary>
    /// <param name="services">The dependency injection service collection.</param>
    /// <param name="configurePerformance">Optional delegate to configure <see cref="PerformanceOptions"/>.</param>
    /// <param name="moduleApplicationAssemblies">Module Application assemblies whose MediatR requests should receive BuildingBlocks pipeline behaviors.</param>
    public static IServiceCollection AddBuildingBlocksApplication(
        this IServiceCollection services,
        Action<PerformanceOptions>? configurePerformance = null,
        params Assembly[] moduleApplicationAssemblies)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IValidator<PaginationRequest>, PaginationRequestValidator>();

        if (configurePerformance is not null)
        {
            services.Configure(configurePerformance);
        }
        else
        {
            services.AddOptions<PerformanceOptions>();
        }

        if (moduleApplicationAssemblies is { Length: > 0 })
        {
            services.AddBuildingBlocksPipelineBehaviors(moduleApplicationAssemblies);
        }

        return services;
    }
}
