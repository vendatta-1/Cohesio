namespace Cohesio.IAM.Application.Tenant.Errors;

public static class TenantIamErrorCodes
{
    public static readonly TenantIamErrorCode ActorRequired = new("TenantIam.ActorRequired");
    public static readonly TenantIamErrorCode InvalidActorContext = new("TenantIam.InvalidActorContext");
    public static readonly TenantIamErrorCode AccountNotFound = new("TenantIam.AccountNotFound");
    public static readonly TenantIamErrorCode AccountAlreadyExists = new("TenantIam.AccountAlreadyExists");
    public static readonly TenantIamErrorCode AccountNotEligible = new("TenantIam.AccountNotEligible");
    public static readonly TenantIamErrorCode MembershipNotFound = new("TenantIam.MembershipNotFound");
    public static readonly TenantIamErrorCode MembershipAlreadyExists = new("TenantIam.MembershipAlreadyExists");
    public static readonly TenantIamErrorCode MembershipNotEligible = new("TenantIam.MembershipNotEligible");
    public static readonly TenantIamErrorCode PermissionNotFound = new("TenantIam.PermissionNotFound");
    public static readonly TenantIamErrorCode PermissionInactive = new("TenantIam.PermissionInactive");
    public static readonly TenantIamErrorCode RoleNotFound = new("TenantIam.RoleNotFound");
    public static readonly TenantIamErrorCode RoleCodeAlreadyExists = new("TenantIam.RoleCodeAlreadyExists");
    public static readonly TenantIamErrorCode RoleInactive = new("TenantIam.RoleInactive");
    public static readonly TenantIamErrorCode RoleNotAssignableToTenant = new("TenantIam.RoleNotAssignableToTenant");
    public static readonly TenantIamErrorCode RoleAssignmentNotFound = new("TenantIam.RoleAssignmentNotFound");
    public static readonly TenantIamErrorCode DelegationNotFound = new("TenantIam.DelegationNotFound");
    public static readonly TenantIamErrorCode DelegationRequired = new("TenantIam.DelegationRequired");
    public static readonly TenantIamErrorCode DomainRuleViolation = new("TenantIam.DomainRuleViolation");
}
