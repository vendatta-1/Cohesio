using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Public Academy login command accepting a raw Google OIDC ID token verified cryptographically
/// server-side via Google JWKS before matching an immutable linked subject inside the current Academy.
/// </summary>
public sealed record LoginAcademyWithGoogleCommand(
    Guid AcademyId,
    string IdToken,
    string? UserAgent = null,
    string? IpAddress = null) : ICommand<AuthSignInOutcomeDto>
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(LoginAcademyWithGoogleCommand)} {{ AcademyId = {AcademyId}, IdToken = [REDACTED] }}";
}
