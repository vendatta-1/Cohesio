namespace Cohesio.BuildingBlocks.Application.Results;

public sealed record ValidationError(IErrorCode Code, string Message, string? PropertyName = null);
