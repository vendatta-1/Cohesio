using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Public Tenant sign-in command accepting a raw Google OIDC ID token that is cryptographically verified
/// server-side via Google JWKS before matching an immutable linked subject.
/// </summary>
public sealed record SignInTenantWithGoogleCommand(
    string IdToken,
    Guid? RequestedTenantId = null,
    string? UserAgent = null,
    string? IpAddress = null) : ICommand<AuthSignInOutcomeDto>
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(SignInTenantWithGoogleCommand)} {{ IdToken = [REDACTED], RequestedTenantId = {RequestedTenantId} }}";
}
