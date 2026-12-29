using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Command to confirm TOTP MFA enrollment for the authenticated Tenant Account.
/// The verification code is redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record ConfirmTenantMfaEnrollmentCommand(string VerificationCode) : ICommand<MfaRecoveryCodesDto>
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(ConfirmTenantMfaEnrollmentCommand)} {{ VerificationCode = [REDACTED] }}";
}
