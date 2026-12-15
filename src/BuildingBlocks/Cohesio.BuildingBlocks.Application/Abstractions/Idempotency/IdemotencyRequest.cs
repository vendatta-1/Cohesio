namespace Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;

public sealed record IdempotencyRequest
{
    public string Key { get; }
    public IdempotencyScope Scope { get; }
    public Guid? ScopeId { get; }
    public string OperationName { get; }
    public string RequestHash { get; }

    public IdempotencyRequest(
        string key,
        IdempotencyScope scope,
        Guid? scopeId,
        string operationName,
        string requestHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestHash);

        if (!Enum.IsDefined(scope))
            throw new ArgumentOutOfRangeException(nameof(scope));

        if (scope == IdempotencyScope.Platform && scopeId.HasValue)
            throw new ArgumentException(
                "Platform scope must not have a ScopeId.",
                nameof(scopeId));

        if (scope is IdempotencyScope.Tenant or IdempotencyScope.Academy
            && (!scopeId.HasValue || scopeId.Value == Guid.Empty))
        {
            throw new ArgumentException(
                "Tenant and Academy scopes require a valid ScopeId.",
                nameof(scopeId));
        }

        Key = key;
        Scope = scope;
        ScopeId = scopeId;
        OperationName = operationName;
        RequestHash = requestHash;
    }
}