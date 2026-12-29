using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Command to reset a Tenant Account's password using a short-lived, single-use opaque reset token.
/// Both <see cref="Token"/> and <see cref="NewPassword"/> are redacted from <see cref="ToString"/> output.
/// </summary>
/// <param name="Token">Single-use opaque reset token dispatched out-of-band.</param>
/// <param name="NewPassword">Replacement password meeting Tenant complexity rules.</param>
public sealed record ResetTenantPasswordCommand(
    string Token,
    string NewPassword) : ICommand
{
    /// <summary>Returns a redacted representation safe for structured logs and exception diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(ResetTenantPasswordCommand)} {{ Token = [REDACTED], NewPassword = [REDACTED] }}";
}
