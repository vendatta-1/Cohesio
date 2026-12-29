namespace Cohesio.IAM.Domain.Tenant.RoleAssignments;

public enum TenantRoleAssignmentStatus
{
    Pending = 1,
    Active = 2,
    Suspended = 3,
    Revoked = 4,
    Expired = 5
}
