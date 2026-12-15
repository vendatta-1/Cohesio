namespace Cohesio.BuildingBlocks.Application.Results;

/// <summary>
/// Describes a validation error and, optionally, the property associated with it.
/// </summary>
/// <param name="Code">The code identifying the validation error.</param>
/// <param name="Message">A description of the validation error.</param>
/// <param name="PropertyName">The name of the invalid property, if applicable.</param>
public sealed record ValidationError(IErrorCode Code, string Message, string? PropertyName = null);
