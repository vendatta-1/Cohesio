using Cohesio.BuildingBlocks.Application.Behaviors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cohesio.BuildingBlocks.Application.Tests.Behaviors;

public sealed class PerformanceBehaviorTests
{
    [Fact]
    public async Task GenericBehavior_ShouldUseRequestSpecificThreshold()
    {
        var options = new PerformanceOptions
        {
            DefaultThresholdMilliseconds = int.MaxValue,
            QueryThresholdMilliseconds = int.MaxValue,
            RequestThresholds = { [typeof(SampleQuery).FullName!] = 0 }
        };
        var logger = new RecordingLogger<PerformanceBehavior<SampleQuery, string>>();
        var behavior = new PerformanceBehavior<SampleQuery, string>(
            logger,
            Options.Create(options));

        await behavior.Handle(
            new SampleQuery(),
            _ => Task.FromResult(Result.Success("response")),
            CancellationToken.None);

        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Warning
            && entry.Message.Contains("Threshold: 0 ms", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GenericBehavior_ShouldUseQueryThresholdWhenNoRequestOverrideExists()
    {
        var options = new PerformanceOptions
        {
            DefaultThresholdMilliseconds = int.MaxValue,
            QueryThresholdMilliseconds = 0
        };
        var logger = new RecordingLogger<PerformanceBehavior<SampleQuery, string>>();
        var behavior = new PerformanceBehavior<SampleQuery, string>(
            logger,
            Options.Create(options));

        await behavior.Handle(
            new SampleQuery(),
            _ => Task.FromResult(Result.Success("response")),
            CancellationToken.None);

        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Warning
            && entry.Message.Contains("Threshold: 0 ms", StringComparison.Ordinal));
    }

    [Fact]
    public async Task NonGenericBehavior_ShouldUseCommandThreshold()
    {
        var options = new PerformanceOptions
        {
            DefaultThresholdMilliseconds = int.MaxValue,
            CommandThresholdMilliseconds = 0
        };
        var logger = new RecordingLogger<PerformanceBehavior<SampleCommand>>();
        var behavior = new PerformanceBehavior<SampleCommand>(
            logger,
            Options.Create(options));

        await behavior.Handle(
            new SampleCommand(),
            _ => Task.FromResult(Result.Success()),
            CancellationToken.None);

        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Warning
            && entry.Message.Contains("Threshold: 0 ms", StringComparison.Ordinal));
    }

    [Fact]
    public async Task NonGenericBehavior_ShouldUseDefaultThresholdForOtherRequests()
    {
        var options = new PerformanceOptions
        {
            DefaultThresholdMilliseconds = int.MaxValue,
            CommandThresholdMilliseconds = 0
        };
        var logger = new RecordingLogger<PerformanceBehavior<SampleRequest>>();
        var behavior = new PerformanceBehavior<SampleRequest>(
            logger,
            Options.Create(options));

        await behavior.Handle(
            new SampleRequest(),
            _ => Task.FromResult(Result.Success()),
            CancellationToken.None);

        Assert.Empty(logger.Entries);
    }

    [Fact]
    public async Task GenericBehavior_ShouldMeasureWhenNextThrows()
    {
        var logger = new RecordingLogger<PerformanceBehavior<SampleQuery, string>>();
        var behavior = new PerformanceBehavior<SampleQuery, string>(
            logger,
            Options.Create(new PerformanceOptions { QueryThresholdMilliseconds = 0 }));

        await Assert.ThrowsAsync<InvalidOperationException>(() => behavior.Handle(
            new SampleQuery(),
            _ => Task.FromException<Result<string>>(new InvalidOperationException()),
            CancellationToken.None));

        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Warning);
    }

    private sealed record SampleQuery : IQuery<string>;

    private sealed record SampleCommand : ICommand;

    private sealed record SampleRequest : IRequest<Result>;
}