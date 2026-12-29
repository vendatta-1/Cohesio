using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Command to confirm TOTP MFA enrollment for the authenticated Academy account.
/// The verification code is redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record ConfirmAcademyMfaEnrollmentCommand(
    Guid AcademyId,
    string VerificationCode) : ICommand<MfaRecoveryCodesDto>
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(ConfirmAcademyMfaEnrollmentCommand)} {{ AcademyId = {AcademyId}, VerificationCode = [REDACTED] }}";
}
