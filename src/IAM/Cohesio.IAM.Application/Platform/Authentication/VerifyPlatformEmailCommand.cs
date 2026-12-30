using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Command to verify a Platform Operator's email address using a single-use Identity confirmation token.
/// The verification token is redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record VerifyPlatformEmailCommand(string Email, string Token) : ICommand
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(VerifyPlatformEmailCommand)} {{ Email = {Email}, Token = [REDACTED] }}";
}
