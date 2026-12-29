using System;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Infrastructure.Platform.Authentication;

/// <summary>
/// Persisted Platform Operator authentication session and rotated refresh-token record stored in <c>platform_iam</c>.
/// Stores only the SHA-256 hash of the refresh token and tracks a <see cref="TokenFamilyId"/> to detect replay attacks.
/// </summary>
public sealed class PlatformAuthSession
{
    public Guid Id { get; set; }
    public Guid PlatformOperatorId { get; set; }
    public Guid IdentityUserId { get; set; }
    public Guid TokenFamilyId { get; set; }
    public string RefreshTokenHash { get; set; } = string.Empty;
    public AuthAssuranceLevel Assurance { get; set; }
    public DateTimeOffset IssuedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
    public Guid? ReplacedBySessionId { get; set; }
    public string? UserAgent { get; set; }
    public string? IpAddress { get; set; }

    /// <summary>Returns true when the session is neither revoked nor expired as of <paramref name="utcNow"/>.</summary>
    public bool IsActiveAt(DateTimeOffset utcNow) => RevokedAtUtc is null && ExpiresAtUtc > utcNow;
}
