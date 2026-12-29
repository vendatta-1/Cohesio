using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Cohesio.BuildingBlocks.Presentation.Filters;

/// <summary>
/// Reusable Minimal API <see cref="IEndpointFilter"/> that records endpoint execution start, completion,
/// and elapsed milliseconds using structured logging without logging request bodies or credentials.
/// </summary>
public sealed class RequestLoggingEndpointFilter(
    ILogger<RequestLoggingEndpointFilter> logger) : IEndpointFilter
{
    /// <inheritdoc />
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var result = await next(context);
            stopwatch.Stop();

            logger.LogInformation(
                "Executed endpoint {Method} {Path} in {ElapsedMs} ms (TraceId: {TraceId}).",
                httpContext.Request.Method,
                httpContext.Request.Path,
                stopwatch.ElapsedMilliseconds,
                httpContext.TraceIdentifier);

            return result;
        }
        catch
        {
            stopwatch.Stop();
            logger.LogWarning(
                "Endpoint {Method} {Path} threw an exception after {ElapsedMs} ms (TraceId: {TraceId}).",
                httpContext.Request.Method,
                httpContext.Request.Path,
                stopwatch.ElapsedMilliseconds,
                httpContext.TraceIdentifier);
            throw;
        }
    }
}
