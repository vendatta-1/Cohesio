using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Command to disable TOTP MFA for the authenticated Platform Operator after dual verification.
/// Password and verification code fields are redacted from <see cref="ToString"/> output.
/// </summary>
/// <param name="CurrentPassword">Operator's current password.</param>
/// <param name="VerificationCode">Active TOTP code or single-use recovery code.</param>
/// <param name="IsRecoveryCode">True when <paramref name="VerificationCode"/> is a recovery code.</param>
public sealed record DisablePlatformMfaCommand(
    string CurrentPassword,
    string VerificationCode,
    bool IsRecoveryCode = false) : ICommand
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(DisablePlatformMfaCommand)} {{ CurrentPassword = [REDACTED], VerificationCode = [REDACTED], IsRecoveryCode = {IsRecoveryCode} }}";
}
