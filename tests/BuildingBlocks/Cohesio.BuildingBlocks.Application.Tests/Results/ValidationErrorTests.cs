using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.BuildingBlocks.Application.Tests.Results;

public sealed class ValidationErrorTests
{
    [Fact]
    public void ValidationError_ShouldPreserveCodeMessageAndPropertyName()
    {
        var code = new TestErrorCode("Input.Invalid");
        var error = new ValidationError(code, "Must be supplied.", "Name");

        Assert.Same(code, error.Code);
        Assert.Equal("Must be supplied.", error.Message);
        Assert.Equal("Name", error.PropertyName);
    }

    [Fact]
    public void ValidationError_ShouldSupportValueEquality()
    {
        var first = new ValidationError(new TestErrorCode("Input.Invalid"), "Invalid", "Name");
        var second = new ValidationError(new TestErrorCode("Input.Invalid"), "Invalid", "Name");

        Assert.Equal(first, second);
    }

    private sealed record TestErrorCode(string Value) : IErrorCode;
}