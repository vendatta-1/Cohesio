namespace Cohesio.BuildingBlocks.Presentation.Middleware;

/// <summary>
/// Standard HTTP header names used for client-supplied idempotency keys on retryable mutation endpoints.
/// </summary>
public static class IdempotencyHeaders
{
    /// <summary>HTTP request header carrying the client-generated idempotency key.</summary>
    public const string IdempotencyKey = "Idempotency-Key";
}
