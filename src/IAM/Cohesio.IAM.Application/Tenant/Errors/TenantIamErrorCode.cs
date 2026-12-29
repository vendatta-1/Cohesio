using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Tenant.Errors;

public sealed record TenantIamErrorCode(string Value) : IErrorCode;
