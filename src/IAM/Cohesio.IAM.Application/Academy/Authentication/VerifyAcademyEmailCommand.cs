using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Command to verify an Academy account's email address using a single-use verification token.
/// The verification token is redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record VerifyAcademyEmailCommand(
    Guid AcademyId,
    string Email,
    string Token) : ICommand
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(VerifyAcademyEmailCommand)} {{ AcademyId = {AcademyId}, Email = {Email}, Token = [REDACTED] }}";
}
