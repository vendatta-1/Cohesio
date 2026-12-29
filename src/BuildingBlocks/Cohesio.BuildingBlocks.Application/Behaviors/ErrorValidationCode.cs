using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.BuildingBlocks.Application.Behaviors;

/// <summary>
/// Represents a strongly typed error code used for application request validation failures.
/// </summary>
/// <param name="Value">The stable string value of the validation error code.</param>
public sealed record ErrorValidationCode(string Value) : IErrorCode;
