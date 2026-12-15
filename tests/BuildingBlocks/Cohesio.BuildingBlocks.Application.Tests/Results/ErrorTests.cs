
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.BuildingBlocks.Application.Tests.Results;

public sealed class ErrorTests
{
    [Fact]
    public void None_ShouldHaveEmptyCodeAndMessage()
    {
        var error = Error.None;

        Assert.Equal(string.Empty, error.Code);
        Assert.Equal(string.Empty, error.Message);
        Assert.Equal(ErrorType.Failure, error.ErrorType);
    }

    [Fact]
    public void Failure_ShouldCreateError()
    {
        var error = Error.Failure(
            TestErrorCodes.GeneralFailure,
            "Test Description");

        Assert.Equal(TestErrorCodes.GeneralFailure.Value, error.Code);
        Assert.Equal("Test Description", error.Message);
        Assert.Equal(ErrorType.Failure, error.ErrorType);
    }

    [Fact]
    public void NotFound_ShouldCreateError()
    {
        var error = Error.NotFound(
            TestErrorCodes.GeneralFailure,
            "Resource not found.");

        Assert.Equal(ErrorType.NotFound, error.ErrorType);
    }

    [Fact]
    public void Unauthorized_ShouldCreateError()
    {
        var error = Error.Unauthorized(
            TestErrorCodes.GeneralFailure,
            "Authentication required.");

        Assert.Equal(ErrorType.Unauthorized, error.ErrorType);
    }

    [Fact]
    public void Forbidden_ShouldCreateError()
    {
        var error = Error.Forbidden(
            TestErrorCodes.GeneralFailure,
            "Access denied.");

        Assert.Equal(ErrorType.Forbidden, error.ErrorType);
    }

    [Fact]
    public void Conflict_ShouldCreateError()
    {
        var error = Error.Conflict(
            TestErrorCodes.GeneralFailure,
            "Resource conflict.");

        Assert.Equal(ErrorType.Conflict, error.ErrorType);
    }

    [Fact]
    public void Validation_ShouldCreateError()
    {
        var error = Error.Validation(
            TestErrorCodes.GeneralFailure,
            "Invalid input.");

        Assert.Equal(ErrorType.Validation, error.ErrorType);
    }

    [Fact]
    public void Constructor_ShouldThrowWhenCodeIsNull()
    {
        Assert.Throws<ArgumentNullException>(
            () => new Error(null!, "Description", ErrorType.Failure));
    }

    [Fact]
    public void Constructor_ShouldThrowWhenMessageIsNull()
    {
        Assert.Throws<ArgumentNullException>(
            () => new Error(TestErrorCodes.GeneralFailure, null!, ErrorType.Failure));
    }

    [Fact]
    public void Constructor_ShouldThrowWhenCodeValueIsEmpty()
    {
        var code = new TestErrorCode(string.Empty);

        Assert.Throws<ArgumentException>(
            () => new Error(code, "Description", ErrorType.Failure));
    }

    [Fact]
    public void Constructor_ShouldThrowWhenCodeValueIsWhitespace()
    {
        var code = new TestErrorCode("   ");

        Assert.Throws<ArgumentException>(
            () => new Error(code, "Description", ErrorType.Failure));
    }
}
