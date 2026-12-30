using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Authenticated Academy account command to link a cryptographically verified Google ID token
/// or GitHub OAuth authorization code to the caller's Academy account.
/// </summary>
public sealed record LinkAcademyVerifiedExternalProviderCommand(
    Guid AcademyId,
    ExternalAuthProvider Provider,
    string? IdToken = null,
    string? Code = null,
    string? RedirectUri = null,
    string? State = null,
    string? CodeVerifier = null) : ICommand
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(LinkAcademyVerifiedExternalProviderCommand)} {{ AcademyId = {AcademyId}, Provider = {Provider}, IdToken = [REDACTED], Code = [REDACTED], State = [REDACTED], CodeVerifier = [REDACTED] }}";
}
