
using Cohesio.BuildingBlocks.Application.Abstractions.Time;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;

public sealed class IdempotencyRecord
{
    public Guid Id { get; private set; }

    public string Key { get; private set; }

    public IdempotencyScope Scope { get; private set; }

    public Guid? ScopeId { get; private set; }

    public string OperationName { get; private set; }

    public string RequestHash { get; private set; }

    public IdempotencyHashAlgorithm HashAlgorithm { get; private set; }

    public IdempotencyStatus Status { get; private set; }

    public string? Response { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public DateTimeOffset? ExpiresAtUtc { get; private set; }

    public string? FailureCode { get; private set; }

    /// <summary>Parameterless constructor required by EF Core materialization.</summary>
    private IdempotencyRecord()
    {
        Key = string.Empty;
        OperationName = string.Empty;
        RequestHash = string.Empty;
    }

    public IdempotencyRecord(
        string key,
        IdempotencyScope scope,
        Guid? scopeId,
        string operationName,
        string requestHash,
        IdempotencyHashAlgorithm hashAlgorithm,
        IClock clock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestHash);
        ArgumentNullException.ThrowIfNull(clock);

        if (!Enum.IsDefined(scope))
            throw new ArgumentOutOfRangeException(nameof(scope));

        if (!Enum.IsDefined(hashAlgorithm))
            throw new ArgumentOutOfRangeException(nameof(hashAlgorithm));

        if (scope == IdempotencyScope.Platform && scopeId.HasValue)
            throw new ArgumentException(
                "Platform scope must not have a ScopeId.",
                nameof(scopeId));

        if ((scope is IdempotencyScope.Tenant or IdempotencyScope.Academy)
            && (!scopeId.HasValue || scopeId.Value == Guid.Empty))
        {
            throw new ArgumentException(
                "Tenant and Academy scopes require a valid ScopeId.",
                nameof(scopeId));
        }

        Id = Guid.NewGuid();
        Key = key;
        Scope = scope;
        ScopeId = scopeId;
        OperationName = operationName;
        RequestHash = requestHash;
        HashAlgorithm = hashAlgorithm;
        Status = IdempotencyStatus.Processing;
        CreatedAtUtc = clock.UtcNow;
    }

    public void Complete(
        string response,
        DateTimeOffset expiresAtUtc,
        IClock clock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(response);
        ArgumentNullException.ThrowIfNull(clock);

        EnsureProcessing();

        var completedAtUtc = clock.UtcNow;

        if (expiresAtUtc <= completedAtUtc)
            throw new ArgumentOutOfRangeException(
                nameof(expiresAtUtc),
                "Expiration must be later than completion time.");

        Response = response;
        CompletedAtUtc = completedAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        FailureCode = null;
        Status = IdempotencyStatus.Completed;
    }

    public void Fail(string failureCode, IClock clock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(failureCode);
        ArgumentNullException.ThrowIfNull(clock);

        EnsureProcessing();

        FailureCode = failureCode;
        Status = IdempotencyStatus.Failed;
    }

    private void EnsureProcessing()
    {
        if (Status != IdempotencyStatus.Processing)
        {
            throw new InvalidOperationException(
                $"Cannot change an idempotency record in '{Status}' state.");
        }
    }
}
