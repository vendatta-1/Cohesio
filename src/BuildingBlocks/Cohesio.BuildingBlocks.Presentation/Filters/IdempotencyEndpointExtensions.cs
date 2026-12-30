using System;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Cohesio.BuildingBlocks.Presentation.Filters;

/// <summary>
/// Fluent Minimal API extensions for attaching <see cref="IdempotencyEndpointFilter"/> to retryable write endpoints
/// and replaying stored idempotent HTTP responses.
/// </summary>
public static class IdempotencyEndpointExtensions
{
    /// <summary>Attaches <see cref="IdempotencyEndpointFilter"/> to a Minimal API endpoint.</summary>
    public static TBuilder WithIdempotency<TBuilder>(
        this TBuilder builder,
        IdempotencyScope scope,
        string operationName,
        bool requireKey = false,
        int ttlHours = 24)
        where TBuilder : IEndpointConventionBuilder
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddEndpointFilter(new IdempotencyEndpointFilter(scope, operationName, requireKey, ttlHours));
    }

    /// <summary>Creates an <see cref="IResult"/> that replays a stored idempotent HTTP response.</summary>
    internal static IResult ReplayIdempotent(this IResultExtensions _, StoredIdempotentHttpResponse stored) =>
        new ReplayedIdempotentResult(stored);
}
