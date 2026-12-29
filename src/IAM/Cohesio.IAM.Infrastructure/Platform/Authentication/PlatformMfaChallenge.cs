using System;

namespace Cohesio.IAM.Infrastructure.Platform.Authentication;

/// <summary>
/// Short-lived pending MFA challenge issued after Platform Operator primary credential verification
/// and consumed once upon successful second-factor verification.
/// </summary>
public sealed class PlatformMfaChallenge
{
    public Guid Id { get; set; }
    public string ChallengeTokenHash { get; set; } = string.Empty;
    public Guid PlatformOperatorId { get; set; }
    public Guid IdentityUserId { get; set; }
    public DateTimeOffset IssuedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? ConsumedAtUtc { get; set; }
}
