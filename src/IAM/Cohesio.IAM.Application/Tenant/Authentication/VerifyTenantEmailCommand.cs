using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Command to verify a Tenant Account's email address using a single-use Identity confirmation token.
/// The verification token is redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record VerifyTenantEmailCommand(string Email, string Token) : ICommand
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(VerifyTenantEmailCommand)} {{ Email = {Email}, Token = [REDACTED] }}";
}
