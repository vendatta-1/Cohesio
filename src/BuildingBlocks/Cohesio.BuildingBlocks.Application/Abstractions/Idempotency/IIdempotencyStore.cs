namespace Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;

public interface IIdempotencyStore
{
    Task<IdempotencyAcquisitionResult> TryAcquireAsync(
        IdempotencyRequest request,
        CancellationToken cancellationToken = default);

    Task CompleteAsync(
        Guid recordId,
        string response,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken = default);

    Task FailAsync(
        Guid recordId,
        string failureCode,
        CancellationToken cancellationToken = default);
}
