using System.Diagnostics;
using Cohesio.BuildingBlocks.Application.Results;
using MediatR;
using Microsoft.Extensions.Logging;
namespace Cohesio.BuildingBlocks.Application.Behaviors;

/// <summary>
/// Logs the start, outcome, and duration of requests that return a value.
/// </summary>
/// <typeparam name="TRequest">The request type being handled.</typeparam>
/// <typeparam name="TResponse">The type of value returned by the request.</typeparam>
public class LoggingBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, Result<TResponse>>
    where TRequest : IRequest<Result<TResponse>>
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoggingBehavior{TRequest, TResponse}"/> class.
    /// </summary>
    /// <param name="logger">The logger used to record request activity.</param>
    public LoggingBehavior(
        ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Logs request execution and returns the result produced by the next pipeline step.
    /// </summary>
    /// <param name="request">The request being handled.</param>
    /// <param name="next">The next pipeline step.</param>
    /// <param name="cancellationToken">A token that can cancel the request.</param>
    /// <returns>The result produced by the next pipeline step.</returns>
    public async Task<Result<TResponse>> Handle(TRequest request, RequestHandlerDelegate<Result<TResponse>> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var stopwatch = Stopwatch.StartNew();
        _logger.LogInformation(
            "Handling request {RequestName}",
            requestName);
        try
        {
            var result = await next(cancellationToken);
            stopwatch.Stop();
            if (result.IsSuccess)
            {
                _logger.LogInformation(
                    "Request {RequestName} completed successfully in {ElapsedMilliseconds} ms",
                    requestName,
                    stopwatch.ElapsedMilliseconds);            }
            else
            {
                _logger.LogWarning(
                    "Request {RequestName} completed with failure in {ElapsedMilliseconds} ms. ErrorCode: {ErrorCode}",
                    requestName,
                    stopwatch.ElapsedMilliseconds,
                    result.Error.Code);
            }

            return result;
        }
        catch (Exception exception)
        {
            stopwatch.Stop();

            _logger.LogError(
                exception,
                "Request {RequestName} failed after {ElapsedMilliseconds} ms",
                requestName,
                stopwatch.ElapsedMilliseconds);

            throw;
        }
    }
}
