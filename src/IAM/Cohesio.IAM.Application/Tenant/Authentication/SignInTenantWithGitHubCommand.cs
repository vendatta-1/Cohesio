using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Public Tenant sign-in command exchanging a GitHub OAuth 2.0 authorization code (with PKCE and CSRF state)
/// server-side before matching an immutable linked GitHub user ID.
/// </summary>
public sealed record SignInTenantWithGitHubCommand(
    string Code,
    string RedirectUri,
    string State,
    string? CodeVerifier = null,
    Guid? RequestedTenantId = null,
    string? UserAgent = null,
    string? IpAddress = null) : ICommand<AuthSignInOutcomeDto>
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(SignInTenantWithGitHubCommand)} {{ Code = [REDACTED], RedirectUri = {RedirectUri}, State = [REDACTED], CodeVerifier = [REDACTED], RequestedTenantId = {RequestedTenantId} }}";
}
