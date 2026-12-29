namespace Cohesio.BuildingBlocks.Application.Behaviors;

/// <summary>
/// Provides standardized error codes used by application request validation behaviors.
/// </summary>
public static class ErrorValidationCodes
{
    /// <summary>Error code emitted when incoming request data fails FluentValidation rules.</summary>
    public static readonly ErrorValidationCode InputInvalidData = new("Input.InvalidData");
}
