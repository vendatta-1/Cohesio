using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Command to verify a pending Academy MFA challenge using a TOTP code or single-use recovery code.
/// Sensitive challenge and MFA code fields are redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record VerifyAcademyMfaCommand(
    Guid AcademyId,
    string ChallengeId,
    string Code,
    bool IsRecoveryCode = false,
    string? UserAgent = null,
    string? IpAddress = null) : ICommand<AuthSignInOutcomeDto>
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(VerifyAcademyMfaCommand)} {{ AcademyId = {AcademyId}, ChallengeId = [REDACTED], Code = [REDACTED], IsRecoveryCode = {IsRecoveryCode} }}";
}
