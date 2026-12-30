using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Public Academy login command exchanging a GitHub OAuth 2.0 authorization code (with PKCE and CSRF state)
/// server-side before matching an immutable linked GitHub user ID inside the current Academy.
/// </summary>
public sealed record LoginAcademyWithGitHubCommand(
    Guid AcademyId,
    string Code,
    string RedirectUri,
    string State,
    string? CodeVerifier = null,
    string? UserAgent = null,
    string? IpAddress = null) : ICommand<AuthSignInOutcomeDto>
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(LoginAcademyWithGitHubCommand)} {{ AcademyId = {AcademyId}, Code = [REDACTED], RedirectUri = {RedirectUri}, State = [REDACTED], CodeVerifier = [REDACTED] }}";
}
