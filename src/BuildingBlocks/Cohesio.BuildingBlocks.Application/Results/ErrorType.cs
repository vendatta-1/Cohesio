namespace Cohesio.BuildingBlocks.Application.Results;

/// <summary>
/// Defines the categories of application errors.
/// </summary>
public enum ErrorType
{
    Validation = 1,
    Unauthorized = 2,
    Forbidden = 3,
    NotFound = 4,
    Conflict = 5,
    Failure = 6
}