namespace Cohesio.IAM.Application.Academy.Errors;

/// <summary>
/// Stable machine-readable error codes owned exclusively by the Academy IAM identity context.
/// </summary>
public static class AcademyIamErrorCodes
{
    public static readonly AcademyIamErrorCode ActorRequired = new("AcademyIam.ActorRequired");
    public static readonly AcademyIamErrorCode InvalidActorContext = new("AcademyIam.InvalidActorContext");
    public static readonly AcademyIamErrorCode AccountNotFound = new("AcademyIam.AccountNotFound");
    public static readonly AcademyIamErrorCode AccountAlreadyExists = new("AcademyIam.AccountAlreadyExists");
    public static readonly AcademyIamErrorCode AccountNotEligible = new("AcademyIam.AccountNotEligible");
    public static readonly AcademyIamErrorCode MembershipNotFound = new("AcademyIam.MembershipNotFound");
    public static readonly AcademyIamErrorCode MembershipAlreadyExists = new("AcademyIam.MembershipAlreadyExists");
    public static readonly AcademyIamErrorCode MembershipNotEligible = new("AcademyIam.MembershipNotEligible");
    public static readonly AcademyIamErrorCode PermissionNotFound = new("AcademyIam.PermissionNotFound");
    public static readonly AcademyIamErrorCode PermissionInactive = new("AcademyIam.PermissionInactive");
    public static readonly AcademyIamErrorCode RoleNotFound = new("AcademyIam.RoleNotFound");
    public static readonly AcademyIamErrorCode RoleCodeAlreadyExists = new("AcademyIam.RoleCodeAlreadyExists");
    public static readonly AcademyIamErrorCode RoleInactive = new("AcademyIam.RoleInactive");
    public static readonly AcademyIamErrorCode BranchNotInAcademy = new("AcademyIam.BranchNotInAcademy");
    public static readonly AcademyIamErrorCode RoleAssignmentNotFound = new("AcademyIam.RoleAssignmentNotFound");
    public static readonly AcademyIamErrorCode DelegationNotFound = new("AcademyIam.DelegationNotFound");
    public static readonly AcademyIamErrorCode DelegationRequired = new("AcademyIam.DelegationRequired");
    public static readonly AcademyIamErrorCode AcademyNotFound = new("AcademyIam.AcademyNotFound");
    public static readonly AcademyIamErrorCode OwnershipViolation = new("AcademyIam.OwnershipViolation");
    public static readonly AcademyIamErrorCode DomainRuleViolation = new("AcademyIam.DomainRuleViolation");
}
