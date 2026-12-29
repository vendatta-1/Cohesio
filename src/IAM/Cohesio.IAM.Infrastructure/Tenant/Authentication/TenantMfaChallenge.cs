using System;

namespace Cohesio.IAM.Infrastructure.Tenant.Authentication;

/// <summary>
/// Short-lived pending MFA challenge issued after Tenant Account primary credential verification.
/// </summary>
public sealed class TenantMfaChallenge
{
    public Guid Id { get; set; }
    public string ChallengeTokenHash { get; set; } = string.Empty;
    public Guid TenantAccountId { get; set; }
    public Guid IdentityUserId { get; set; }
    public Guid? RequestedTenantId { get; set; }
    public DateTimeOffset IssuedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? ConsumedAtUtc { get; set; }
}
