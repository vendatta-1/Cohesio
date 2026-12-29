using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Presentation.Exceptions;
using Cohesio.BuildingBlocks.Presentation.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Cohesio.BuildingBlocks.Presentation.Tests;

/// <summary>
/// Verifies <see cref="GlobalExceptionHandler"/> RFC 7807 mapping and <see cref="CorrelationIdMiddleware"/> header propagation.
/// </summary>
public sealed class BuildingBlocksPresentationMiddlewareTests
{
    [Fact]
    public async Task GlobalExceptionHandler_maps_domain_rule_and_hides_internal_500_details()
    {
        var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);

        var domainContext = new DefaultHttpContext { Response = { Body = new MemoryStream() } };
        domainContext.TraceIdentifier = "trace-domain";
        var handledDomain = await handler.TryHandleAsync(
            domainContext,
            new DomainRuleViolationException("Cannot reactivate deactivated operator."),
            CancellationToken.None);

        Assert.True(handledDomain);
        Assert.Equal(StatusCodes.Status422UnprocessableEntity, domainContext.Response.StatusCode);

        var serverContext = new DefaultHttpContext { Response = { Body = new MemoryStream() } };
        serverContext.TraceIdentifier = "trace-500";
        var handledServer = await handler.TryHandleAsync(
            serverContext,
            new InvalidOperationException("Sensitive SQL connection error secret"),
            CancellationToken.None);

        Assert.True(handledServer);
        Assert.Equal(StatusCodes.Status500InternalServerError, serverContext.Response.StatusCode);

        serverContext.Response.Body.Position = 0;
        var json = await new StreamReader(serverContext.Response.Body).ReadToEndAsync();
        Assert.DoesNotContain("Sensitive SQL connection error secret", json);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("INTERNAL_ERROR", doc.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task CorrelationIdMiddleware_preserves_supplied_correlation_id_and_generates_request_id()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationIdHeaders.CorrelationId] = "corr-12345";

        var middleware = new CorrelationIdMiddleware(
            _ => Task.CompletedTask,
            NullLogger<CorrelationIdMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        Assert.Equal("corr-12345", context.TraceIdentifier);
        Assert.Equal("corr-12345", context.Items[CorrelationIdHeaders.CorrelationId]);
        Assert.False(string.IsNullOrWhiteSpace(context.Items[CorrelationIdHeaders.RequestId]?.ToString()));
    }
}
