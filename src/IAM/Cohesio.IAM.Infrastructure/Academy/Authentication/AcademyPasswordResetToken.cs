using System;

namespace Cohesio.IAM.Infrastructure.Academy.Authentication;

/// <summary>
/// Persisted short-lived, single-use Academy password-reset token record stored in <c>academy_iam.password_reset_tokens</c>.
/// Stores only the SHA-256 hash of the opaque Base64Url reset token bound strictly to one <see cref="AcademyId"/>.
/// </summary>
public sealed class AcademyPasswordResetToken
{
    public Guid Id { get; set; }
    public Guid AcademyId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public Guid AcademyAccountId { get; set; }
    public Guid IdentityUserId { get; set; }
    public DateTimeOffset IssuedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? ConsumedAtUtc { get; set; }
    public DateTimeOffset? RevokedAtUtc { get; set; }
}
