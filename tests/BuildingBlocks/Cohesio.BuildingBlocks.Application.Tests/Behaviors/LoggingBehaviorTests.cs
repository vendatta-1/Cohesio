using Cohesio.BuildingBlocks.Application.Behaviors;
using Cohesio.BuildingBlocks.Application.Results;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Cohesio.BuildingBlocks.Application.Tests.Behaviors;

public sealed class LoggingBehaviorTests
{
    [Fact]
    public async Task GenericBehavior_ShouldLogSuccessfulExecutionWithoutRequestPayload()
    {
        const string secret = "sensitive-request-value";
        var logger = new RecordingLogger<LoggingBehavior<SampleQuery, string>>();
        var behavior = new LoggingBehavior<SampleQuery, string>(logger);
        RequestHandlerDelegate<Result<string>> next = _ =>
            Task.FromResult(Result.Success("response"));

        var result = await behavior.Handle(
            new SampleQuery(secret),
            next,
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Information);
        Assert.DoesNotContain(secret, string.Join(" ", logger.Entries.Select(entry => entry.Message)));
    }

    [Fact]
    public async Task NonGenericBehavior_ShouldLogFailureAsWarning()
    {
        var logger = new RecordingLogger<LoggingBehavior<SampleCommand>>();
        var behavior = new LoggingBehavior<SampleCommand>(logger);
        var failure = Result.Failure(Error.Failure(
            new SampleErrorCode("Order.Invalid"),
            "Invalid order."));

        var result = await behavior.Handle(
            new SampleCommand("private-value"),
            _ => Task.FromResult(failure),
            CancellationToken.None);

        Assert.Same(failure, result);
        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Warning
            && entry.Message.Contains("Order.Invalid", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GenericBehavior_ShouldLogAndRethrowUnexpectedException()
    {
        var logger = new RecordingLogger<LoggingBehavior<SampleQuery, string>>();
        var behavior = new LoggingBehavior<SampleQuery, string>(logger);
        var exception = new InvalidOperationException("handler failed");

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => behavior.Handle(
            new SampleQuery("private-value"),
            _ => Task.FromException<Result<string>>(exception),
            CancellationToken.None));

        Assert.Same(exception, thrown);
        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Error
            && ReferenceEquals(exception, entry.Exception));
    }

    private sealed record SampleQuery(string Value) : IRequest<Result<string>>;

    private sealed record SampleCommand(string Value) : IRequest<Result>;

    private sealed record SampleErrorCode(string Value) : IErrorCode;
}