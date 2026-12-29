using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Command to rotate a Tenant refresh token and optionally switch the active Tenant context bound into the new JWT.
/// The opaque <see cref="RefreshToken"/> is redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record RefreshTenantSessionCommand(
    string RefreshToken,
    Guid? RequestedTenantId = null,
    string? UserAgent = null,
    string? IpAddress = null) : ICommand<AuthTokenPairDto>
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(RefreshTenantSessionCommand)} {{ RefreshToken = [REDACTED], RequestedTenantId = {RequestedTenantId} }}";
}
