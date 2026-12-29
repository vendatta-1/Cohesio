using Cohesio.IAM.Domain.Platform.RoleAssignments;

namespace Cohesio.IAM.Application.Platform.Authorization;

public sealed record PlatformAuthorizationDecision(
    bool IsAllowed,
    string Reason,
    PlatformRoleAssignmentId? MatchedAssignmentId = null)
{
    public static PlatformAuthorizationDecision Allow(PlatformRoleAssignmentId assignmentId) =>
        new(true, "Authorized", assignmentId);

    public static PlatformAuthorizationDecision Deny(string reason) =>
        new(false, reason);
}
