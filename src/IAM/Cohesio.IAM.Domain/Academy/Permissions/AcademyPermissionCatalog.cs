namespace Cohesio.IAM.Domain.Academy.Permissions;

/// <summary>
/// Stable Academy IAM permission codes defined in the Academy IAM Authorization Catalog.
/// </summary>
public static class AcademyPermissionCatalog
{
    public const string AccountsRead = "iam.accounts.read";
    public const string AccountsUpdate = "iam.accounts.update";
    public const string AccountsSuspend = "iam.accounts.suspend";
    public const string AccountsReactivate = "iam.accounts.reactivate";
    public const string AccountsDeactivate = "iam.accounts.deactivate";
    public const string AccountsSessionsRead = "iam.accounts.sessions.read";
    public const string AccountsSessionsRevoke = "iam.accounts.sessions.revoke";

    public const string MembershipsRead = "iam.memberships.read";
    public const string MembershipsSuspend = "iam.memberships.suspend";
    public const string MembershipsReactivate = "iam.memberships.reactivate";
    public const string MembershipsRevoke = "iam.memberships.revoke";

    public const string RolesRead = "iam.roles.read";
    public const string RolesCreate = "iam.roles.create";
    public const string RolesUpdate = "iam.roles.update";
    public const string RolesDeactivate = "iam.roles.deactivate";
    public const string RolesAssign = "iam.roles.assign";
    public const string RolesRevoke = "iam.roles.revoke";
    public const string RolesAssignmentsRead = "iam.roles.assignments.read";

    public const string PermissionsRead = "iam.permissions.read";
    public const string RolesPermissionsRead = "iam.roles.permissions.read";
    public const string RolesPermissionsManage = "iam.roles.permissions.manage";

    public const string DelegationsRead = "iam.delegations.read";
    public const string DelegationsCreate = "iam.delegations.create";
    public const string DelegationsUpdate = "iam.delegations.update";
    public const string DelegationsSuspend = "iam.delegations.suspend";
    public const string DelegationsRevoke = "iam.delegations.revoke";

    public const string InvitationsRead = "iam.invitations.read";
    public const string InvitationsCreate = "iam.invitations.create";
    public const string InvitationsResend = "iam.invitations.resend";
    public const string InvitationsRevoke = "iam.invitations.revoke";

    public const string SecurityPolicyRead = "iam.security-policy.read";
    public const string SecurityPolicyUpdate = "iam.security-policy.update";
    public const string SecurityEventsRead = "iam.security-events.read";
    public const string AuditRead = "iam.audit.read";
}
