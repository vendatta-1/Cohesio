using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;



public sealed record IdempotencyRequest(
    string Key,
    IdempotencyScope Scope,
    Guid? ScopeId,
    string OperationName,
    string RequestHash);