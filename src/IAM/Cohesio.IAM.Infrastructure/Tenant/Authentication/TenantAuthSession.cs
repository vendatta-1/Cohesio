using System;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Infrastructure.Tenant.Authentication;

/// <summary>
/// Persisted Tenant Administration authentication session and rotated refresh-token record stored in <c>tenant_iam</c>.
/// Tracks the active <see cref="ActiveTenantId"/> and <see cref="TokenFamilyId"/> for replay detection.
/// </summary>
public sealed class TenantAuthSession
{
    public Guid Id { get; set; }
    public Guid TenantAccountId { get; set; }
    public Guid IdentityUserId { get; set; }
    public Guid ActiveTenantId { get; set; }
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
