using System.Diagnostics;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cohesio.BuildingBlocks.Application.Behaviors;

/// <summary>
/// Logs a warning when a request returning a non-generic result exceeds its configured duration threshold.
/// </summary>
/// <typeparam name="TRequest">The request type being handled.</typeparam>
public class PerformanceBehavior<TRequest>
    : IPipelineBehavior<TRequest, Result>
    where TRequest : IRequest<Result>
{
    private readonly ILogger<PerformanceBehavior<TRequest>> _logger;
    private readonly PerformanceOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="PerformanceBehavior{TRequest}"/> class.
    /// </summary>
    /// <param name="logger">The logger used to report slow requests.</param>
    /// <param name="options">The configured performance thresholds.</param>
    public PerformanceBehavior(
        ILogger<PerformanceBehavior<TRequest>> logger,
        IOptions<PerformanceOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    /// <summary>
    /// Measures request execution and logs a warning if its duration meets or exceeds the applicable threshold.
    /// </summary>
    /// <param name="request">The request being handled.</param>
    /// <param name="next">The next pipeline step.</param>
    /// <param name="cancellationToken">A token that can cancel the request.</param>
    /// <returns>The result produced by the next pipeline step.</returns>
    public async Task<Result> Handle(
        TRequest request,
        RequestHandlerDelegate<Result> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).FullName ?? typeof(TRequest).Name;
        var threshold = GetThreshold(requestName);

        var stopwatch = Stopwatch.StartNew();

        try
        {
            return await next(cancellationToken);
        }
        finally
        {
            stopwatch.Stop();

            if (stopwatch.Elapsed.TotalMilliseconds >= threshold)
            {
                _logger.LogWarning(
                    "Long running request {RequestName} took {ElapsedMilliseconds} ms. Threshold: {ThresholdMilliseconds} ms",
                    requestName,
                    stopwatch.Elapsed.TotalMilliseconds,
                    threshold);
            }
        }
    }

    /// <summary>
    /// Gets the threshold configured for this request, falling back to the command or default threshold.
    /// </summary>
    /// <param name="requestName">The request's fully qualified type name.</param>
    /// <returns>The threshold in milliseconds.</returns>
    private int GetThreshold(string requestName)
    {
        if (_options.RequestThresholds.TryGetValue(requestName, out var requestThreshold))
            return requestThreshold;

        if (typeof(ICommand).IsAssignableFrom(typeof(TRequest)))
            return _options.CommandThresholdMilliseconds;

        return _options.DefaultThresholdMilliseconds;
    }
}

/// <summary>
/// Provides reflection helpers used to inspect generic request types.
/// </summary>
internal static class PerformanceUtils
{
    /// <summary>
    /// Determines whether a type implements or inherits an instance of a generic type definition.
    /// </summary>
    /// <param name="genericType">The open generic type definition to search for.</param>
    /// <param name="type">The type whose interfaces are inspected.</param>
    /// <returns><see langword="true"/> if the type implements the generic type; otherwise, <see langword="false"/>.</returns>
    public static bool IsAssignableFromGeneric(
        this Type genericType,
        Type type)
    {
        return type.GetInterfaces().Any(i =>
            i.IsGenericType &&
            i.GetGenericTypeDefinition() == genericType);
    }
}