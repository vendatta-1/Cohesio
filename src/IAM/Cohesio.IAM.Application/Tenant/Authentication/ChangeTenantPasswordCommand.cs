using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Command allowing an authenticated Tenant Account to change its password after verifying current credentials.
/// Both password fields are redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record ChangeTenantPasswordCommand(
    string CurrentPassword,
    string NewPassword) : ICommand
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(ChangeTenantPasswordCommand)} {{ CurrentPassword = [REDACTED], NewPassword = [REDACTED] }}";
}
