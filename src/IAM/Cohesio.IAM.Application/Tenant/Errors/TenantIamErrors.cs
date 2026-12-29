using System;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Tenant.Errors;

public static class TenantIamErrors
{
    public static Error ActorRequired() =>
        Error.Unauthorized(TenantIamErrorCodes.ActorRequired, "An authenticated actor is required.");

    public static Error InvalidActorContext(string reason) =>
        Error.Forbidden(TenantIamErrorCodes.InvalidActorContext, reason);

    public static Error AccountNotFound(Guid accountId) =>
        Error.NotFound(TenantIamErrorCodes.AccountNotFound, $"Tenant Account '{accountId}' was not found.");

    public static Error AccountAlreadyExists(Guid identityUserId) =>
        Error.Conflict(TenantIamErrorCodes.AccountAlreadyExists, $"A Tenant Account already exists for Identity User '{identityUserId}'.");

    public static Error AccountNotEligible(Guid accountId) =>
        Error.Forbidden(TenantIamErrorCodes.AccountNotEligible, $"Tenant Account '{accountId}' is not active or eligible.");

    public static Error MembershipNotFound(Guid membershipId) =>
        Error.NotFound(TenantIamErrorCodes.MembershipNotFound, $"Tenant Membership '{membershipId}' was not found.");

    public static Error MembershipAlreadyExists(Guid accountId, Guid tenantId) =>
        Error.Conflict(TenantIamErrorCodes.MembershipAlreadyExists, $"Tenant Account '{accountId}' already has an active or pending membership in Tenant '{tenantId}'.");

    public static Error MembershipNotEligible(Guid membershipId) =>
        Error.Forbidden(TenantIamErrorCodes.MembershipNotEligible, $"Tenant Membership '{membershipId}' is not eligible.");

    public static Error PermissionNotFound(string codeOrId) =>
        Error.NotFound(TenantIamErrorCodes.PermissionNotFound, $"Tenant Permission '{codeOrId}' was not found.");

    public static Error PermissionInactive(string code) =>
        Error.Conflict(TenantIamErrorCodes.PermissionInactive, $"Tenant Permission '{code}' is inactive.");

    public static Error RoleNotFound(Guid roleId) =>
        Error.NotFound(TenantIamErrorCodes.RoleNotFound, $"Tenant Role '{roleId}' was not found.");

    public static Error RoleCodeAlreadyExists(string code) =>
        Error.Conflict(TenantIamErrorCodes.RoleCodeAlreadyExists, $"Tenant Role with code '{code}' already exists in this ownership namespace.");

    public static Error RoleInactive(Guid roleId) =>
        Error.Conflict(TenantIamErrorCodes.RoleInactive, $"Tenant Role '{roleId}' is inactive.");

    public static Error RoleNotAssignableToTenant(Guid roleId, Guid tenantId) =>
        Error.Forbidden(TenantIamErrorCodes.RoleNotAssignableToTenant, $"Tenant Role '{roleId}' cannot be assigned inside Tenant '{tenantId}'.");

    public static Error RoleAssignmentNotFound(Guid assignmentId) =>
        Error.NotFound(TenantIamErrorCodes.RoleAssignmentNotFound, $"Tenant Role Assignment '{assignmentId}' was not found.");

    public static Error DelegationNotFound(Guid delegationId) =>
        Error.NotFound(TenantIamErrorCodes.DelegationNotFound, $"Tenant Authorization Delegation '{delegationId}' was not found.");

    public static Error DelegationRequired(string reason) =>
        Error.Forbidden(TenantIamErrorCodes.DelegationRequired, reason);

    public static Error DomainRuleViolation(string message) =>
        Error.Conflict(TenantIamErrorCodes.DomainRuleViolation, message);
}
