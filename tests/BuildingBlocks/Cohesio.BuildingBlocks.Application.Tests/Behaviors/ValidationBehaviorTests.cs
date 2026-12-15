using Cohesio.BuildingBlocks.Application.Behaviors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using FluentValidation;
using MediatR;

namespace Cohesio.BuildingBlocks.Application.Tests.Behaviors;

public sealed class ValidationBehaviorTests
{
    [Fact]
    public async Task Handle_WithNoValidators_ShouldCallNextWithCancellationToken()
    {
        var behavior = new ValidationBehavior<SampleRequest, string>([]);
        using var cancellationSource = new CancellationTokenSource();
        var nextCalled = false;
        RequestHandlerDelegate<Result<string>> next = token =>
        {
            nextCalled = true;
            Assert.Equal(cancellationSource.Token, token);
            return Task.FromResult(Result.Success("handled"));
        };

        var result = await behavior.Handle(
            new SampleRequest("valid"),
            next,
            cancellationSource.Token);

        Assert.True(nextCalled);
        Assert.True(result.IsSuccess);
        Assert.Equal("handled", result.Value);
    }

    [Fact]
    public async Task Handle_WithMultipleValidValidators_ShouldCallNextOnce()
    {
        var firstValidator = new InlineValidator<SampleRequest>();
        firstValidator.RuleFor(request => request.Name).NotEmpty();
        var secondValidator = new InlineValidator<SampleRequest>();
        secondValidator.RuleFor(request => request.Name).MinimumLength(3);
        var behavior = new ValidationBehavior<SampleRequest, string>(
            [firstValidator, secondValidator]);
        var nextCalls = 0;

        var result = await behavior.Handle(
            new SampleRequest("valid"),
            _ =>
            {
                nextCalls++;
                return Task.FromResult(Result.Success("handled"));
            },
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, nextCalls);
        Assert.Equal("handled", result.Value);
    }

    [Fact]
    public async Task Handle_WithValidationFailures_ShouldSkipNextAndReturnInputError()
    {
        var validationRuns = 0;
        var validators = new IValidator<SampleRequest>[]
        {
            CreateFailingValidator(
                () => Interlocked.Increment(ref validationRuns),
                "Name is required."),
            CreateFailingValidator(
                () => Interlocked.Increment(ref validationRuns),
                "Name must contain at least three characters.")
        };
        var behavior = new ValidationBehavior<SampleRequest, string>(validators);
        var nextCalled = false;

        RequestHandlerDelegate<Result<string>> next = _ =>
        {
            nextCalled = true;
            return Task.FromResult(Result.Success("handled"));
        };

        var result = await behavior.Handle(
            new SampleRequest("invalid"),
            next,
            CancellationToken.None);

        Assert.Equal(2, validationRuns);
        Assert.False(nextCalled);
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorValidationCodes.InputInvalidData.Value, result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.ErrorType);
        Assert.Contains("Name is required.", result.Error.Message, StringComparison.Ordinal);
        Assert.Contains("Name must contain at least three characters.", result.Error.Message, StringComparison.Ordinal);
        Assert.Collection(
            result.ValidationErrors,
            error =>
            {
                Assert.Equal("Name", error.PropertyName);
                Assert.Equal("Name is required.", error.Message);
            },
            error =>
            {
                Assert.Equal("Name", error.PropertyName);
                Assert.Equal("Name must contain at least three characters.", error.Message);
            });
    }

    [Fact]
    public async Task Handle_ShouldPassCancellationTokenToValidators()
    {
        var observedToken = CancellationToken.None;
        var validator = new InlineValidator<SampleRequest>();
        validator.RuleFor(request => request.Name)
            .MustAsync(async (_, cancellationToken) =>
            {
                observedToken = cancellationToken;
                await Task.Yield();
                return true;
            });
        var behavior = new ValidationBehavior<SampleRequest, string>([validator]);
        using var cancellationSource = new CancellationTokenSource();

        await behavior.Handle(
            new SampleRequest("valid"),
            _ => Task.FromResult(Result.Success("handled")),
            cancellationSource.Token);

        Assert.Equal(cancellationSource.Token, observedToken);
    }

    private static IValidator<SampleRequest> CreateFailingValidator(
        Action onValidation,
        string message)
    {
        var validator = new InlineValidator<SampleRequest>();
        validator.RuleFor(request => request.Name)
            .Must(value =>
            {
                onValidation();
                return false;
            })
            .WithMessage(message);

        return validator;
    }

    private sealed record SampleRequest(string Name) : ICommand<string>;
}