using System;
using Cohesio.BuildingBlocks.Presentation.Exceptions;
using Cohesio.BuildingBlocks.Presentation.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.BuildingBlocks.Presentation;

/// <summary>
/// Dependency-injection and middleware pipeline extensions for shared BuildingBlocks HTTP presentation concerns.
/// </summary>
public static class DependencyInjection
{
    /// <summary>Registers RFC 7807 <c>ProblemDetails</c> and <see cref="GlobalExceptionHandler"/>.</summary>
    public static IServiceCollection AddBuildingBlocksPresentation(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }

    /// <summary>Attaches <see cref="CorrelationIdMiddleware"/> and ASP.NET Core global exception handling.</summary>
    public static IApplicationBuilder UseBuildingBlocksPresentation(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseExceptionHandler();

        return app;
    }
}
