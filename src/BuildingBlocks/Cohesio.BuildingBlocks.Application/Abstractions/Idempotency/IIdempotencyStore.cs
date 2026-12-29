namespace Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;

/// <summary>
/// Coordinates the acquisition and completion of idempotent operation records.
/// </summary>
public interface IIdempotencyStore
{
    /// <summary>Attempts to acquire the record matching a request's key, scope, operation, and request hash.</summary>
    /// <param name="request">The identity and content hash of the operation being processed.</param>
    /// <param name="cancellationToken">A token that can cancel the store operation.</param>
    /// <returns>An outcome indicating whether the request acquired a new record or matched an existing record.</returns>
    Task<IdempotencyAcquisitionResult> TryAcquireAsync(
        IdempotencyRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Marks an acquired record as completed and stores the response for subsequent matching requests.</summary>
    /// <param name="recordId">The identifier of the record to complete.</param>
    /// <param name="response">The response to retain for the completed operation.</param>
    /// <param name="expiresAtUtc">The UTC time after which the completed record expires.</param>
    /// <param name="cancellationToken">A token that can cancel the store operation.</param>
    /// <returns>A task that represents the asynchronous store operation.</returns>
    Task CompleteAsync(
        Guid recordId,
        string response,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken = default);

    /// <summary>Marks an acquired record as failed.</summary>
    /// <param name="recordId">The identifier of the record to fail.</param>
    /// <param name="failureCode">The code describing the processing failure.</param>
    /// <param name="cancellationToken">A token that can cancel the store operation.</param>
    /// <returns>A task that represents the asynchronous store operation.</returns>
    Task FailAsync(
        Guid recordId,
        string failureCode,
        CancellationToken cancellationToken = default);
}
