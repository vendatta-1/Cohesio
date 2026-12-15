namespace Cohesio.BuildingBlocks.Application.Results;

/// <summary>
/// Defines the categories of application errors.
/// </summary>
public enum ErrorType
{
    /// <summary>An error caused by invalid input or failed validation.</summary>
    Validation = 1,
    /// <summary>An error caused by a request that is not authenticated.</summary>
    Unauthorized = 2,
    /// <summary>An error caused by a request that is not permitted.</summary>
    Forbidden = 3,
    /// <summary>An error indicating that the requested resource was not found.</summary>
    NotFound = 4,
    /// <summary>An error caused by a conflict with the current state.</summary>
    Conflict = 5,
    /// <summary>An error representing a general operation failure.</summary>
    Failure = 6
}