using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Command to reset a Platform Operator's password using a short-lived, single-use opaque reset token.
/// Both <see cref="Token"/> and <see cref="NewPassword"/> are redacted from <see cref="ToString"/> output.
/// </summary>
/// <param name="Token">Single-use opaque reset token dispatched out-of-band (validated server-side by SHA-256 hash).</param>
/// <param name="NewPassword">Replacement password subject to Platform password policy.</param>
public sealed record ResetPlatformPasswordCommand(
    string Token,
    string NewPassword) : ICommand
{
    /// <summary>Returns a redacted representation safe for structured logs and exception diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(ResetPlatformPasswordCommand)} {{ Token = [REDACTED], NewPassword = [REDACTED] }}";
}
