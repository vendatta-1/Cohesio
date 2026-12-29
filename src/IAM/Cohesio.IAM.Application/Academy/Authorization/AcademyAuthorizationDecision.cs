using Cohesio.IAM.Domain.Academy.RoleAssignments;

namespace Cohesio.IAM.Application.Academy.Authorization;

/// <summary>
/// Result of evaluating an <see cref="AcademyAuthorizationRequest"/>, including audit reason and matching assignment.
/// </summary>
public sealed record AcademyAuthorizationDecision(
    bool IsAllowed,
    string Reason,
    AcademyRoleAssignmentId? MatchedAssignmentId = null)
{
    /// <summary>Creates an explicit allow decision referencing the authorizing assignment.</summary>
    public static AcademyAuthorizationDecision Allow(AcademyRoleAssignmentId assignmentId) =>
        new(true, "Authorized", assignmentId);

    /// <summary>Creates an explicit fail-closed deny decision with a non-sensitive reason.</summary>
    public static AcademyAuthorizationDecision Deny(string reason) =>
        new(false, reason);
}
