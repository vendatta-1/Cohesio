using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.BuildingBlocks.Application.Tests.Results;

internal sealed record TestErrorCode(string Value) : IErrorCode;

internal static class TestErrorCodes
{
    public static readonly TestErrorCode GeneralFailure =
        new("Tests.General.Failure");
}