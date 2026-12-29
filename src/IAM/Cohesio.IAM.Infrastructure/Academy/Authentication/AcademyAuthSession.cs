using System;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Infrastructure.Academy.Authentication;

/// <summary>
/// Persisted Academy authentication session and rotated refresh-token record stored inside the Academy's
/// own isolated <c>academy_iam.auth_sessions</c> table.
/// </summary>
public sealed class AcademyAuthSession
{
    public Guid Id { get; set; }
    public Guid AcademyId { get; set; }
    public Guid AcademyAccountId { get; set; }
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
