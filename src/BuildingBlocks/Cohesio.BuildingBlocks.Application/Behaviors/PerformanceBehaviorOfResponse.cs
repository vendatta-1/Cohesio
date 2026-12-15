using System.Diagnostics;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cohesio.BuildingBlocks.Application.Behaviors;

/// <summary>
/// Logs a warning when a request returning a value exceeds its configured duration threshold.
/// </summary>
/// <typeparam name="TRequest">The request type being handled.</typeparam>
/// <typeparam name="TResponse">The type of value returned by the request.</typeparam>
public class PerformanceBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, Result<TResponse>>
    where TRequest : IRequest<Result<TResponse>>
{
    private readonly ILogger<PerformanceBehavior<TRequest, TResponse>> _logger;
    private readonly PerformanceOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="PerformanceBehavior{TRequest, TResponse}"/> class.
    /// </summary>
    /// <param name="logger">The logger used to report slow requests.</param>
    /// <param name="options">The configured performance thresholds.</param>
    public PerformanceBehavior(
        ILogger<PerformanceBehavior<TRequest, TResponse>> logger,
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
    public async Task<Result<TResponse>> Handle(
        TRequest request,
        RequestHandlerDelegate<Result<TResponse>> next,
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
    /// Gets the threshold configured for this request, falling back to its query, command, or default threshold.
    /// </summary>
    /// <param name="requestName">The request's fully qualified type name.</param>
    /// <returns>The threshold in milliseconds.</returns>
    private int GetThreshold(string requestName)
    {
        if (_options.RequestThresholds.TryGetValue(requestName, out var requestThreshold))
            return requestThreshold;

        if (typeof(IQuery<>).IsAssignableFromGeneric(typeof(TRequest)))
            return _options.QueryThresholdMilliseconds;

        if (typeof(ICommand).IsAssignableFrom(typeof(TRequest)) ||
            typeof(ICommand<>).IsAssignableFromGeneric(typeof(TRequest)))
            return _options.CommandThresholdMilliseconds;

        return _options.DefaultThresholdMilliseconds;
    }
}