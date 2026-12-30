using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Tenancy.Application.Errors;

/// <summary>Machine-readable error code for the Tenancy module.</summary>
public sealed record TenancyErrorCode(string Value) : IErrorCode;
