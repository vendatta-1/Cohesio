using System;

namespace Cohesio.IAM.Infrastructure.Academy.Authentication;

/// <summary>
/// Short-lived pending MFA challenge issued inside an Academy's isolated <c>academy_iam.mfa_challenges</c> table.
/// </summary>
public sealed class AcademyMfaChallenge
{
    public Guid Id { get; set; }
    public Guid AcademyId { get; set; }
    public string ChallengeTokenHash { get; set; } = string.Empty;
    public Guid AcademyAccountId { get; set; }
    public Guid IdentityUserId { get; set; }
    public DateTimeOffset IssuedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? ConsumedAtUtc { get; set; }
}
