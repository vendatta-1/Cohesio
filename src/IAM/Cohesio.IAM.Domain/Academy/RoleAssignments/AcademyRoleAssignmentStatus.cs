namespace Cohesio.IAM.Domain.Academy.RoleAssignments;

/// <summary>
/// Defines the explicit lifecycle states of an <see cref="AcademyRoleAssignment"/> (ADR-0022 §7).
/// </summary>
/// <remarks>
/// Only <see cref="Active"/> assignments inside their UTC effective window may grant permissions.
/// <see cref="Revoked"/> and <see cref="Expired"/> are terminal states.
/// </remarks>
public enum AcademyRoleAssignmentStatus
{
    /// <summary>The assignment was created and is awaiting activation or approval.</summary>
    Pending = 1,

    /// <summary>The assignment is active and eligible for authorization within its effective period.</summary>
    Active = 2,

    /// <summary>The assignment is temporarily disabled and grants no permissions.</summary>
    Suspended = 3,

    /// <summary>The assignment has been permanently withdrawn and cannot be reactivated.</summary>
    Revoked = 4,

    /// <summary>The assignment has passed its effective end timestamp and grants no permissions.</summary>
    Expired = 5
}
