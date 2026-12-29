using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Command allowing an authenticated Platform Operator to change their own password after proving current knowledge.
/// Both passwords are redacted from <see cref="ToString"/> output.
/// </summary>
/// <param name="CurrentPassword">Current account password verified against ASP.NET Core Identity.</param>
/// <param name="NewPassword">Replacement password meeting Platform complexity standards.</param>
public sealed record ChangePlatformPasswordCommand(
    string CurrentPassword,
    string NewPassword) : ICommand
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(ChangePlatformPasswordCommand)} {{ CurrentPassword = [REDACTED], NewPassword = [REDACTED] }}";
}
