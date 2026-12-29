namespace Cohesio.BuildingBlocks.Presentation.Middleware;

/// <summary>
/// Standard HTTP header names used for end-to-end request correlation and tracing across Cohesio APIs.
/// </summary>
public static class CorrelationIdHeaders
{
    /// <summary>Header propagating a cross-service correlation identifier.</summary>
    public const string CorrelationId = "X-Correlation-Id";

    /// <summary>Header identifying a single HTTP request execution.</summary>
    public const string RequestId = "X-Request-Id";

    /// <summary>Header selecting the active Tenant administrative context where applicable.</summary>
    public const string TenantId = "X-Tenant-Id";
}
