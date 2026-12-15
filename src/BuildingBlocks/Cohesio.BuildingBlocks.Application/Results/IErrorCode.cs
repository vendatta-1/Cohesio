namespace Cohesio.BuildingBlocks.Application.Results;

/// <summary>
/// Defines a strongly typed application error code.
/// </summary>
public interface IErrorCode
{
    /// <summary>
    /// Gets the string value of the error code.
    /// </summary>
    string Value { get; }
}