using System;

namespace Cohesio.IAM.Infrastructure.Tenant.Authentication;

/// <summary>
/// Persisted short-lived, single-use Tenant password-reset token record stored in <c>tenant_iam.password_reset_tokens</c>.
/// Stores only the SHA-256 hash of the opaque Base64Url reset token; issuing a new token revokes any prior unused tokens.
/// </summary>
public sealed class TenantPasswordResetToken
{
    public Guid Id { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public Guid TenantAccountId { get; set; }
    public Guid IdentityUserId { get; set; }
    public DateTimeOffset IssuedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? ConsumedAtUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
}
