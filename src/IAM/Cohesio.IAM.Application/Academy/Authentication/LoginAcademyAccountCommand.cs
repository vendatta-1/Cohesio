using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Command to authenticate an Academy-local account using email/username and password credentials.
/// Sensitive credential fields are redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record LoginAcademyAccountCommand(
    Guid AcademyId,
    string Identifier,
    string Password,
    string? UserAgent = null,
    string? IpAddress = null) : ICommand<AuthSignInOutcomeDto>
{
    /// <summary>Returns a redacted representation preventing plaintext password leakage in logs.</summary>
    public override string ToString() =>
        $"{nameof(LoginAcademyAccountCommand)} {{ AcademyId = {AcademyId}, Identifier = {Identifier}, Password = [REDACTED] }}";
}
