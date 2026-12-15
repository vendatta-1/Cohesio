using System.Diagnostics;
using Cohesio.BuildingBlocks.Application.Results;
using MediatR;
using Microsoft.Extensions.Logging;
namespace Cohesio.BuildingBlocks.Application.Behaviors;
public class LoggingBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, Result<TResponse>>
    where TRequest : IRequest<Result<TResponse>>
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(
        ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    // Handle implementation comes next.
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
