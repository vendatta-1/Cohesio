using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Offerings.Application.Errors;

/// <summary>Machine-readable error code for Course Offerings.</summary>
public sealed record OfferingsErrorCode(string Value) : IErrorCode;
