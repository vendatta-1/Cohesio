using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;

namespace Cohesio.BuildingBlocks.Application.Tests.Abstractions.Idempotency;

public sealed class IdempotencyRequestTests
{
    [Fact]
    public void Constructor_ShouldCreatePlatformRequestWithoutScopeId()
    {
        var request = new IdempotencyRequest(
            "key",
            IdempotencyScope.Platform,
            null,
            "CreateOrder",
            "request-hash");

        Assert.Equal("key", request.Key);
        Assert.Equal(IdempotencyScope.Platform, request.Scope);
        Assert.Null(request.ScopeId);
        Assert.Equal("CreateOrder", request.OperationName);
        Assert.Equal("request-hash", request.RequestHash);
    }

    [Fact]
    public void Constructor_ShouldRejectBlankIdentityFields()
    {
        Assert.Throws<ArgumentException>(() => new IdempotencyRequest(
            " ", IdempotencyScope.Platform, null, "CreateOrder", "request-hash"));
        Assert.Throws<ArgumentException>(() => new IdempotencyRequest(
            "key", IdempotencyScope.Platform, null, " ", "request-hash"));
        Assert.Throws<ArgumentException>(() => new IdempotencyRequest(
            "key", IdempotencyScope.Platform, null, "CreateOrder", " "));
    }

    [Theory]
    [InlineData(IdempotencyScope.Tenant)]
    [InlineData(IdempotencyScope.Academy)]
    public void Constructor_ShouldRequireNonEmptyScopeIdForScopedRequests(
        IdempotencyScope scope)
    {
        Assert.Throws<ArgumentException>(() => CreateRequest(scope, null));
        Assert.Throws<ArgumentException>(() => CreateRequest(scope, Guid.Empty));

        var scopeId = Guid.NewGuid();
        Assert.Equal(scopeId, CreateRequest(scope, scopeId).ScopeId);
    }

    [Fact]
    public void Constructor_ShouldRejectScopeIdForPlatformRequest()
    {
        Assert.Throws<ArgumentException>(
            () => CreateRequest(IdempotencyScope.Platform, Guid.NewGuid()));
    }

    [Fact]
    public void Constructor_ShouldRejectUndefinedScope()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateRequest((IdempotencyScope)int.MaxValue, null));
    }

    private static IdempotencyRequest CreateRequest(
        IdempotencyScope scope,
        Guid? scopeId)
        => new("key", scope, scopeId, "CreateOrder", "request-hash");
}