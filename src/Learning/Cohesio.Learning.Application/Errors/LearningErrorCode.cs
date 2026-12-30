using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Learning.Application.Errors;

/// <summary>Machine-readable error code for Learning &amp; Enrollment.</summary>
public sealed record LearningErrorCode(string Value) : IErrorCode;
