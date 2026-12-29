using System;

namespace Cohesio.IAM.Infrastructure.Platform.Authentication;

/// <summary>
/// Persisted short-lived, single-use Platform password-reset token record stored in <c>platform_iam.password_reset_tokens</c>.
/// Stores only the SHA-256 hash of the opaque Base64Url reset token; issuing a new token revokes any prior unused tokens.
/// </summary>
public sealed class PlatformPasswordResetToken
{
    public Guid Id { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public Guid PlatformOperatorId { get; set; }
    public Guid IdentityUserId { get; set; }
    public DateTimeOffset IssuedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? ConsumedAtUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
}
