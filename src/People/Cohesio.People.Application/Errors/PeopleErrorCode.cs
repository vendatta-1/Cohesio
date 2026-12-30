using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.People.Application.Errors;

/// <summary>Machine-readable error code for People.</summary>
public sealed record PeopleErrorCode(string Value) : IErrorCode;
