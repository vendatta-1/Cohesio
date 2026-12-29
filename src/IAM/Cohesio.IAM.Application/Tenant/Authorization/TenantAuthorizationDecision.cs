using Cohesio.IAM.Domain.Tenant.RoleAssignments;

namespace Cohesio.IAM.Application.Tenant.Authorization;

public sealed record TenantAuthorizationDecision(
    bool IsAllowed,
    string Reason,
    TenantRoleAssignmentId? MatchedAssignmentId = null)
{
    public static TenantAuthorizationDecision Allow(TenantRoleAssignmentId assignmentId) =>
        new(true, "Authorized", assignmentId);

    public static TenantAuthorizationDecision Deny(string reason) =>
        new(false, reason);
}
