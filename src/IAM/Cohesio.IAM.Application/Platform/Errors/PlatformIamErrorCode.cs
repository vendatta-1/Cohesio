using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Platform.Errors;

public sealed record PlatformIamErrorCode(string Value) : IErrorCode;
