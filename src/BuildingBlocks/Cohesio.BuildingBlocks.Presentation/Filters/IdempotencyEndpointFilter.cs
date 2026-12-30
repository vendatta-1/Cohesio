using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Presentation.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.BuildingBlocks.Presentation.Filters;

/// <summary>
/// Minimal API <see cref="IEndpointFilter"/> enforcing retry-safe idempotency via the <c>Idempotency-Key</c> header
/// backed by the owning context's keyed <see cref="IIdempotencyStore"/>.
/// </summary>
public sealed class IdempotencyEndpointFilter(
    IdempotencyScope scope,
    string operationName,
    bool requireKey = false,
    int ttlHours = 24) : IEndpointFilter
{
    private const string ReplayedHeaderName = "Idempotency-Replayed";

    /// <inheritdoc />
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var rawKey = httpContext.Request.Headers[IdempotencyHeaders.IdempotencyKey].ToString().Trim();

        if (string.IsNullOrWhiteSpace(rawKey))
        {
            if (!requireKey)
                return await next(context);

            return TypedResults.Problem(
                title: "Idempotency-Key header is required.",
                detail: $"Operation '{operationName}' requires a non-empty '{IdempotencyHeaders.IdempotencyKey}' header.",
                statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = "Idempotency.KeyRequired" });
        }

        if (rawKey.Length > 128)
        {
            return TypedResults.Problem(
                title: "Invalid Idempotency-Key header.",
                detail: "Idempotency-Key cannot exceed 128 characters.",
                statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = "Idempotency.KeyInvalid" });
        }

        var store = httpContext.RequestServices.GetKeyedService<IIdempotencyStore>(scope)
            ?? httpContext.RequestServices.GetService<IIdempotencyStore>();

        if (store is null)
            return await next(context);

        var scopeId = ResolveScopeId(httpContext, scope);
        if (scope != IdempotencyScope.Platform && (!scopeId.HasValue || scopeId.Value == Guid.Empty))
            return await next(context);

        var hashPayload = new
        {
            Method = httpContext.Request.Method,
            Path = httpContext.Request.Path.Value,
            Arguments = context.Arguments
                .Where(a => a is not null and not HttpContext and not System.Threading.CancellationToken)
                .Where(a => !a!.GetType().IsInterface)
                .ToArray()
        };

        var requestHash = IdempotencyRequestHasher.ComputeSha256(hashPayload);
        var idempotencyRequest = new IdempotencyRequest(rawKey, scope, scopeId, operationName, requestHash);
        var acquisition = await store.TryAcquireAsync(idempotencyRequest, httpContext.RequestAborted);

        if (acquisition.Status == IdempotencyAcquisitionStatus.AlreadyCompleted)
        {
            httpContext.Response.Headers[ReplayedHeaderName] = "true";
            return ReplayStoredResponse(acquisition.Record?.Response);
        }

        if (acquisition.Status == IdempotencyAcquisitionStatus.Conflict)
        {
            return TypedResults.Problem(
                title: "Idempotency key conflict.",
                detail: "This Idempotency-Key was already used with a different request payload.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "Idempotency.KeyConflict" });
        }

        if (acquisition.Status == IdempotencyAcquisitionStatus.AlreadyProcessing)
        {
            return TypedResults.Problem(
                title: "Request already in progress.",
                detail: "Another request with this Idempotency-Key is currently being processed.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "Idempotency.RequestInProgress" });
        }

        if (acquisition.Status == IdempotencyAcquisitionStatus.Failed)
        {
            return TypedResults.Problem(
                title: "Previous idempotent request failed.",
                detail: "A prior request with this Idempotency-Key failed. Retry with a new Idempotency-Key.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "Idempotency.PreviousAttemptFailed" });
        }

        var recordId = acquisition.Record!.Id;
        try
        {
            var result = await next(context);
            var statusCode = ExtractStatusCode(result);

            if (statusCode is >= 200 and < 300)
            {
                var clock = httpContext.RequestServices.GetRequiredService<IClock>();
                var stored = SerializeResult(result, statusCode);
                await store.CompleteAsync(
                    recordId,
                    JsonSerializer.Serialize(stored),
                    clock.UtcNow.AddHours(Math.Max(1, ttlHours)),
                    httpContext.RequestAborted);

                httpContext.Response.Headers[ReplayedHeaderName] = "false";
            }
            else
            {
                await store.FailAsync(recordId, $"HTTP_{statusCode}", httpContext.RequestAborted);
            }

            return result;
        }
        catch
        {
            await store.FailAsync(recordId, "UnhandledException", httpContext.RequestAborted);
            throw;
        }
    }

    private static Guid? ResolveScopeId(HttpContext httpContext, IdempotencyScope scope)
    {
        if (scope == IdempotencyScope.Platform)
            return null;

        if (scope == IdempotencyScope.Academy &&
            httpContext.Request.RouteValues.TryGetValue("academyId", out var rawAcademyId) &&
            Guid.TryParse(rawAcademyId?.ToString(), out var routeAcademyId) &&
            routeAcademyId != Guid.Empty)
        {
            return routeAcademyId;
        }

        var currentActor = httpContext.RequestServices.GetService<ICurrentActor>();
        if (currentActor?.Actor?.ContextId is Guid actorContextId && actorContextId != Guid.Empty)
            return actorContextId;

        if (scope == IdempotencyScope.Tenant &&
            httpContext.Request.Headers.TryGetValue("X-Tenant-Id", out var rawTenantHeader) &&
            Guid.TryParse(rawTenantHeader.ToString(), out var headerTenantId) &&
            headerTenantId != Guid.Empty)
        {
            return headerTenantId;
        }

        return null;
    }

    private static int ExtractStatusCode(object? result)
    {
        if (result is IStatusCodeHttpResult statusCodeResult && statusCodeResult.StatusCode.HasValue)
            return statusCodeResult.StatusCode.Value;

        return StatusCodes.Status200OK;
    }

    private static StoredIdempotentHttpResponse SerializeResult(object? result, int statusCode)
    {
        string? location = null;
        string? bodyJson = null;

        var resultType = result?.GetType();
        if (resultType is not null)
        {
            var locationProp = resultType.GetProperty("Location");
            if (locationProp?.GetValue(result) is string loc)
                location = loc;
        }

        if (result is IValueHttpResult valueResult && valueResult.Value is not null)
            bodyJson = JsonSerializer.Serialize(valueResult.Value);

        return new StoredIdempotentHttpResponse(statusCode, location, bodyJson);
    }

    private static IResult ReplayStoredResponse(string? serialized)
    {
        if (string.IsNullOrWhiteSpace(serialized))
            return Microsoft.AspNetCore.Http.Results.NoContent();

        var stored = JsonSerializer.Deserialize<StoredIdempotentHttpResponse>(serialized);
        if (stored is null)
            return Microsoft.AspNetCore.Http.Results.NoContent();

        return Microsoft.AspNetCore.Http.Results.Extensions.ReplayIdempotent(stored);
    }
}
