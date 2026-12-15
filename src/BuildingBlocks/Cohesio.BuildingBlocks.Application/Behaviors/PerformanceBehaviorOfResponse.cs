using System.Diagnostics;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cohesio.BuildingBlocks.Application.Behaviors;

public class PerformanceBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, Result<TResponse>>
    where TRequest : IRequest<Result<TResponse>>
{
    private readonly ILogger<PerformanceBehavior<TRequest, TResponse>> _logger;
    private readonly PerformanceOptions _options;

    public PerformanceBehavior(
        ILogger<PerformanceBehavior<TRequest, TResponse>> logger,
        IOptions<PerformanceOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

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