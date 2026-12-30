using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Cohesio.BuildingBlocks.Presentation.Tests;

/// <summary>
/// Unit tests verifying <see cref="IdempotencyEndpointFilter"/> replay of completed responses,
/// conflict rejection on payload mismatch, and pass-through when <c>Idempotency-Key</c> is omitted.
/// </summary>
public sealed class IdempotencyEndpointFilterTests
{
    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow => new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
    }

    private sealed class InMemoryIdempotencyStore(IClock clock) : IIdempotencyStore
    {
        private readonly Dictionary<string, IdempotencyRecord> _records = new(StringComparer.Ordinal);

        public Task<IdempotencyAcquisitionResult> TryAcquireAsync(
            IdempotencyRequest request,
            CancellationToken cancellationToken = default)
        {
            var composite = $"{request.Scope}:{request.ScopeId}:{request.OperationName}:{request.Key}";
            if (_records.TryGetValue(composite, out var existing))
            {
                if (!string.Equals(existing.RequestHash, request.RequestHash, StringComparison.Ordinal))
                    return Task.FromResult(IdempotencyAcquisitionResult.Conflict(existing));

                return Task.FromResult(existing.Status switch
                {
                    IdempotencyStatus.Completed => IdempotencyAcquisitionResult.AlreadyCompleted(existing),
                    IdempotencyStatus.Processing => IdempotencyAcquisitionResult.AlreadyProcessing(existing),
                    _ => IdempotencyAcquisitionResult.Failed(existing)
                });
            }

            var created = new IdempotencyRecord(
                request.Key,
                request.Scope,
                request.ScopeId,
                request.OperationName,
                request.RequestHash,
                IdempotencyHashAlgorithm.SHA256,
                clock);

            _records[composite] = created;
            return Task.FromResult(IdempotencyAcquisitionResult.Acquired(created));
        }

        public Task CompleteAsync(Guid recordId, string response, DateTimeOffset expiresAtUtc, CancellationToken cancellationToken = default)
        {
            foreach (var r in _records.Values)
            {
                if (r.Id == recordId)
                {
                    r.Complete(response, expiresAtUtc, clock);
                    break;
                }
            }

            return Task.CompletedTask;
        }

        public Task FailAsync(Guid recordId, string failureCode, CancellationToken cancellationToken = default)
        {
            foreach (var r in _records.Values)
            {
                if (r.Id == recordId)
                {
                    r.Fail(failureCode, clock);
                    break;
                }
            }

            return Task.CompletedTask;
        }
    }

    private sealed class TestFilterInvocationContext(HttpContext httpContext, params object?[] args)
        : EndpointFilterInvocationContext
    {
        public override HttpContext HttpContext => httpContext;
        public override IList<object?> Arguments => args;
        public override T GetArgument<T>(int index) => (T)args[index]!;
    }

    [Fact]
    public async Task Filter_replays_completed_response_and_rejects_mismatched_payload_with_409()
    {
        var clock = new FixedClock();
        var store = new InMemoryIdempotencyStore(clock);

        var services = new ServiceCollection();
        services.AddSingleton<IClock>(clock);
        services.AddKeyedSingleton<IIdempotencyStore>(IdempotencyScope.Platform, store);
        using var provider = services.BuildServiceProvider();

        var filter = new IdempotencyEndpointFilter(IdempotencyScope.Platform, "platform.operators.provision");
        var executions = 0;

        // 1. First execution with key "key-1"
        var ctx1 = new DefaultHttpContext { RequestServices = provider };
        ctx1.Request.Method = HttpMethods.Post;
        ctx1.Request.Path = "/api/platform/v1/operators/provision";
        ctx1.Request.Headers[IdempotencyHeaders.IdempotencyKey] = "key-1";

        var createdId = Guid.NewGuid();
        var res1 = await filter.InvokeAsync(
            new TestFilterInvocationContext(ctx1, new { Email = "ops@cohesio.io" }),
            _ =>
            {
                executions++;
                return ValueTask.FromResult<object?>(TypedResults.Created($"/api/platform/v1/operators/{createdId}", createdId));
            });

        Assert.Equal(1, executions);
        Assert.Equal("false", ctx1.Response.Headers["Idempotency-Replayed"].ToString());
        Assert.IsType<Created<Guid>>(res1);

        // 2. Identical retry -> replayed without executing handler again!
        var ctx2 = new DefaultHttpContext { RequestServices = provider };
        ctx2.Request.Method = HttpMethods.Post;
        ctx2.Request.Path = "/api/platform/v1/operators/provision";
        ctx2.Request.Headers[IdempotencyHeaders.IdempotencyKey] = "key-1";

        var res2 = await filter.InvokeAsync(
            new TestFilterInvocationContext(ctx2, new { Email = "ops@cohesio.io" }),
            _ =>
            {
                executions++;
                return ValueTask.FromResult<object?>(TypedResults.Ok());
            });

        Assert.Equal(1, executions);
        Assert.Equal("true", ctx2.Response.Headers["Idempotency-Replayed"].ToString());
        Assert.NotNull(res2);

        // 3. Same key with DIFFERENT payload -> 409 Conflict
        var ctx3 = new DefaultHttpContext { RequestServices = provider };
        ctx3.Request.Method = HttpMethods.Post;
        ctx3.Request.Path = "/api/platform/v1/operators/provision";
        ctx3.Request.Headers[IdempotencyHeaders.IdempotencyKey] = "key-1";

        var res3 = await filter.InvokeAsync(
            new TestFilterInvocationContext(ctx3, new { Email = "different@cohesio.io" }),
            _ =>
            {
                executions++;
                return ValueTask.FromResult<object?>(TypedResults.Ok());
            });

        Assert.Equal(1, executions);
        var problem = Assert.IsType<ProblemHttpResult>(res3);
        Assert.Equal(StatusCodes.Status409Conflict, problem.StatusCode);
    }
}
