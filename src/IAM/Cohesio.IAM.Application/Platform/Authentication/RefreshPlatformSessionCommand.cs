using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Command to rotate a Platform Operator refresh token and issue a fresh short-lived access token.
/// The opaque <see cref="RefreshToken"/> is redacted from <see cref="ToString"/> output.
/// </summary>
/// <param name="RefreshToken">Opaque refresh token previously issued to the Platform Operator.</param>
/// <param name="UserAgent">Optional client User-Agent metadata.</param>
/// <param name="IpAddress">Optional client IP address metadata.</param>
public sealed record RefreshPlatformSessionCommand(
    string RefreshToken,
    string? UserAgent = null,
    string? IpAddress = null) : ICommand<AuthTokenPairDto>
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(RefreshPlatformSessionCommand)} {{ RefreshToken = [REDACTED], UserAgent = {UserAgent}, IpAddress = {IpAddress} }}";
}
