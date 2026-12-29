using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Command to rotate an Academy refresh token and issue a fresh Academy-scoped access token.
/// The opaque <see cref="RefreshToken"/> is redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record RefreshAcademySessionCommand(
    Guid AcademyId,
    string RefreshToken,
    string? UserAgent = null,
    string? IpAddress = null) : ICommand<AuthTokenPairDto>
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(RefreshAcademySessionCommand)} {{ AcademyId = {AcademyId}, RefreshToken = [REDACTED] }}";
}
