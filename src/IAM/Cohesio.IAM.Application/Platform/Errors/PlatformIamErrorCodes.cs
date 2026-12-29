namespace Cohesio.IAM.Application.Platform.Errors;

public static class PlatformIamErrorCodes
{
    public static readonly PlatformIamErrorCode ActorRequired = new("PlatformIam.ActorRequired");
    public static readonly PlatformIamErrorCode InvalidActorContext = new("PlatformIam.InvalidActorContext");
    public static readonly PlatformIamErrorCode OperatorNotFound = new("PlatformIam.OperatorNotFound");
    public static readonly PlatformIamErrorCode OperatorAlreadyExists = new("PlatformIam.OperatorAlreadyExists");
    public static readonly PlatformIamErrorCode OperatorNotEligible = new("PlatformIam.OperatorNotEligible");
    public static readonly PlatformIamErrorCode PermissionNotFound = new("PlatformIam.PermissionNotFound");
    public static readonly PlatformIamErrorCode PermissionInactive = new("PlatformIam.PermissionInactive");
    public static readonly PlatformIamErrorCode RoleNotFound = new("PlatformIam.RoleNotFound");
    public static readonly PlatformIamErrorCode RoleCodeAlreadyExists = new("PlatformIam.RoleCodeAlreadyExists");
    public static readonly PlatformIamErrorCode RoleInactive = new("PlatformIam.RoleInactive");
    public static readonly PlatformIamErrorCode RoleAssignmentNotFound = new("PlatformIam.RoleAssignmentNotFound");
    public static readonly PlatformIamErrorCode DelegationNotFound = new("PlatformIam.DelegationNotFound");
    public static readonly PlatformIamErrorCode DelegationRequired = new("PlatformIam.DelegationRequired");
    public static readonly PlatformIamErrorCode DomainRuleViolation = new("PlatformIam.DomainRuleViolation");
    public static readonly PlatformIamErrorCode AccessDenied = new("PlatformIam.AccessDenied");
}
