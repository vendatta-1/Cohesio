using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Command to begin TOTP MFA enrollment for the currently authenticated Tenant Account.
/// </summary>
public sealed record BeginTenantMfaEnrollmentCommand : ICommand<MfaEnrollmentDto>;
