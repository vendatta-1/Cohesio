using Cohesio.BuildingBlocks.Application.Exceptions;

namespace Cohesio.BuildingBlocks.Application.Tests.Exceptions;

public sealed class CohesioApplicationExceptionTests
{
    [Fact]
    public void Constructor_ShouldPreserveMessage()
    {
        var exception = new CohesioApplicationException("Application operation failed.");

        Assert.Equal("Application operation failed.", exception.Message);
        Assert.Null(exception.InnerException);
    }

    [Fact]
    public void Constructor_ShouldPreserveInnerException()
    {
        var innerException = new InvalidOperationException("Cause.");
        var exception = new CohesioApplicationException("Application operation failed.", innerException);

        Assert.Equal("Application operation failed.", exception.Message);
        Assert.Same(innerException, exception.InnerException);
    }
}