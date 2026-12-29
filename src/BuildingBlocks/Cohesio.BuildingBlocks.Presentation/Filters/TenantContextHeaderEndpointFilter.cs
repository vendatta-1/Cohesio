using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Presentation.Middleware;
using Microsoft.AspNetCore.Http;

namespace Cohesio.BuildingBlocks.Presentation.Filters;

/// <summary>
/// Reusable Minimal API <see cref="IEndpointFilter"/> validating that any caller-supplied <c>X-Tenant-Id</c>
/// header is a well-formed non-empty <see cref="Guid"/> before the request enters module handlers.
/// Does not authorize access — authoritative membership and permission checks always execute server-side.
/// </summary>
public sealed class TenantContextHeaderEndpointFilter : IEndpointFilter
{
    /// <inheritdoc />
    public ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        if (httpContext.Request.Headers.TryGetValue(CorrelationIdHeaders.TenantId, out var rawValues))
        {
            var raw = rawValues.ToString().Trim();
            if (!Guid.TryParse(raw, out var parsed) || parsed == Guid.Empty)
            {
                return ValueTask.FromResult<object?>(TypedResults.Problem(
                    title: "Invalid tenant context header.",
                    detail: $"Header '{CorrelationIdHeaders.TenantId}' must be a valid non-empty UUID.",
                    statusCode: StatusCodes.Status400BadRequest,
                    extensions: new Dictionary<string, object?>
                    {
                        ["code"] = "VALIDATION_FAILED",
                        ["traceId"] = httpContext.TraceIdentifier
                    }));
            }
        }

        return next(context);
    }
}
