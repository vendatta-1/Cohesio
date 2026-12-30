namespace Cohesio.BuildingBlocks.Presentation.Filters;

/// <summary>
/// Serialized HTTP response envelope stored in <c>idempotency_records</c> so safe retries
/// replay the exact original status code, location header, and JSON body.
/// </summary>
/// <param name="StatusCode">Original HTTP status code.</param>
/// <param name="Location">Optional <c>Location</c> header for <c>201 Created</c> responses.</param>
/// <param name="BodyJson">Serialized JSON response payload, if any.</param>
public sealed record StoredIdempotentHttpResponse(
    int StatusCode,
    string? Location,
    string? BodyJson);
