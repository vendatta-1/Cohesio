using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.BuildingBlocks.Application.Tests.Results;

public sealed class ResultTests
{
    private sealed record TestErrorCode(string Value) : IErrorCode;
    [Fact]
    public void Success_ShouldCreateSuccessfulResult()
    {
        var result = Result.Success();
        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None,result.Error);
    }
    [Fact]
    public void Failure_ShouldCreateFailResult()
    {

        var error = Error.Failure(
            Results.TestErrorCodes.GeneralFailure,
            "Something went wrong.");

        
        var result = Result.Failure(error);

         
        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(error, result.Error);
    }
    
    private sealed class TestResult(bool isSuccess, Error error)
        : Result(isSuccess, error);

    private sealed class TestErrorCodes : IErrorCode
    {
        public string Value => "Test.Code";
    } 
}
