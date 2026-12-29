using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Command to disable TOTP MFA for the authenticated Academy account after dual verification.
/// Password and verification code fields are redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record DisableAcademyMfaCommand(
    Guid AcademyId,
    string CurrentPassword,
    string VerificationCode,
    bool IsRecoveryCode = false) : ICommand
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(DisableAcademyMfaCommand)} {{ AcademyId = {AcademyId}, CurrentPassword = [REDACTED], VerificationCode = [REDACTED], IsRecoveryCode = {IsRecoveryCode} }}";
}
