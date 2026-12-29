using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Academy.Errors;

/// <summary>
/// Strongly typed error code wrapper for Academy IAM application failures.
/// </summary>
/// <param name="Value">Stable machine-readable error code prefixed with <c>AcademyIam.</c>.</param>
public sealed record AcademyIamErrorCode(string Value) : IErrorCode;
