using System.Collections.Generic;

using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.BuildingBlocks.Application.Tests.Results;

public sealed class ResultOfTTests
{
    [Fact]
    public void Success_ShouldReturnSuccessfulResultWithProvidedValue()
    {
        const string expected = "Test Value";

        var result = Result.Success(expected);

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None, result.Error);
        Assert.Equal(expected, result.Value);
    }

    [Fact]
    public void Failure_ShouldReturnFailedResultWithProvidedError()
    {
        var error = Error.Failure(
            TestErrorCodes.GeneralFailure,
            "Something went wrong.");

        var result = Result.Failure<string>(error);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
        Assert.Throws<InvalidOperationException>(()=> result.Value);
    }

    [Fact]
    public void Value_ShouldThrowWhenResultIsFailure()
    {
        var error = Error.Failure(
            TestErrorCodes.GeneralFailure,
            "Something went wrong.");

        var result = Result.Failure<string>(error);

        Assert.Throws<InvalidOperationException>(
            () => _ = result.Value);
    }

    [Fact]
    public void Success_ShouldThrowWhenValueIsNull()
    {
        Assert.Throws<ArgumentNullException>(
            () => Result.Success<string>(null!));
    }

    [Fact]
    public void Success_ShouldSupportValueTypes()
    {
        const int expected = 42;

        var result = Result.Success(expected);

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(expected, result.Value);
    }

    [Fact]
    public void Failure_ShouldThrowWhenErrorIsNone()
    {
        Assert.Throws<ArgumentException>(
            () => Result.Failure<string>(Error.None));
    }

    [Fact]
    public void Failure_ShouldThrowWhenErrorIsNull()
    {
        Assert.Throws<ArgumentNullException>(
            () => Result.Failure<string>(null!));
    }

    [Fact]
    public void Failure_WithValidationErrors_ShouldKeepAnImmutableCopy()
    {
        var error = Error.Validation(TestErrorCodes.GeneralFailure, "Input is invalid.");
        var validationError = new ValidationError(
            TestErrorCodes.GeneralFailure,
            "Name is required.",
            "Name");
        var validationErrors = new List<ValidationError> { validationError };

        var result = Result.Failure<string>(error, validationErrors);
        validationErrors.Clear();

        Assert.Single(result.ValidationErrors);
        Assert.Equal(validationError, result.ValidationErrors[0]);
        Assert.Throws<NotSupportedException>(
            () => ((IList<ValidationError>)result.ValidationErrors).Add(validationError));
    }
}