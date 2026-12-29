using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Command to verify a pending Platform Operator MFA challenge using a TOTP code or single-use recovery code.
/// Sensitive challenge and MFA code fields are redacted from <see cref="ToString"/> output.
/// </summary>
/// <param name="ChallengeId">Opaque short-lived challenge identifier returned from primary sign-in.</param>
/// <param name="Code">Six-digit TOTP code or single-use recovery code.</param>
/// <param name="IsRecoveryCode">True when <paramref name="Code"/> is a recovery code rather than a TOTP code.</param>
/// <param name="UserAgent">Optional client User-Agent metadata.</param>
/// <param name="IpAddress">Optional client IP address metadata.</param>
public sealed record VerifyPlatformMfaCommand(
    string ChallengeId,
    string Code,
    bool IsRecoveryCode = false,
    string? UserAgent = null,
    string? IpAddress = null) : ICommand<AuthSignInOutcomeDto>
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(VerifyPlatformMfaCommand)} {{ ChallengeId = [REDACTED], Code = [REDACTED], IsRecoveryCode = {IsRecoveryCode} }}";
}
