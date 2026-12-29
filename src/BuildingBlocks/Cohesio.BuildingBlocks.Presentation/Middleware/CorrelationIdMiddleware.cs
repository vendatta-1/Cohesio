using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Cohesio.BuildingBlocks.Presentation.Middleware;

/// <summary>
/// Middleware ensuring every incoming HTTP request carries a valid <c>X-Correlation-Id</c> and <c>X-Request-Id</c>,
/// echoing them on the HTTP response and attaching them to the structured logging scope.
/// </summary>
public sealed class CorrelationIdMiddleware(
    RequestDelegate next,
    ILogger<CorrelationIdMiddleware> logger)
{
    /// <summary>Processes the HTTP request with correlation metadata attached.</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveOrGenerate(context.Request.Headers[CorrelationIdHeaders.CorrelationId]);
        var requestId = ResolveOrGenerate(context.Request.Headers[CorrelationIdHeaders.RequestId]);

        context.TraceIdentifier = correlationId;
        context.Items[CorrelationIdHeaders.CorrelationId] = correlationId;
        context.Items[CorrelationIdHeaders.RequestId] = requestId;

        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationIdHeaders.CorrelationId] = correlationId;
            context.Response.Headers[CorrelationIdHeaders.RequestId] = requestId;
            return Task.CompletedTask;
        });

        using (logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId,
            ["RequestId"] = requestId
        }))
        {
            await next(context);
        }
    }

    private static string ResolveOrGenerate(string? headerValue)
    {
        if (!string.IsNullOrWhiteSpace(headerValue) && headerValue.Length <= 128)
            return headerValue.Trim();

        return Guid.NewGuid().ToString("N");
    }
}
