using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Command to disable TOTP MFA for the authenticated Tenant Account after verifying current credentials and MFA.
/// Password and verification code fields are redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record DisableTenantMfaCommand(
    string CurrentPassword,
    string VerificationCode,
    bool IsRecoveryCode = false) : ICommand
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(DisableTenantMfaCommand)} {{ CurrentPassword = [REDACTED], VerificationCode = [REDACTED], IsRecoveryCode = {IsRecoveryCode} }}";
}
