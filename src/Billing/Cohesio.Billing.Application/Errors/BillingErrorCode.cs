using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Billing.Application.Errors;

/// <summary>Machine-readable error code for Billing.</summary>
public sealed record BillingErrorCode(string Value) : IErrorCode;
