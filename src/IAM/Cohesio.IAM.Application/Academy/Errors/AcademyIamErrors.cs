using System;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Academy.Errors;

/// <summary>
/// Standardized <see cref="Error"/> factories for Academy IAM use cases.
/// </summary>
public static class AcademyIamErrors
{
    public static Error ActorRequired() =>
        Error.Unauthorized(AcademyIamErrorCodes.ActorRequired, "An authenticated Academy actor is required.");

    public static Error InvalidActorContext(string reason) =>
        Error.Forbidden(AcademyIamErrorCodes.InvalidActorContext, reason);

    public static Error AccountNotFound(Guid accountId) =>
        Error.NotFound(AcademyIamErrorCodes.AccountNotFound, $"Academy account '{accountId}' was not found.");

    public static Error AccountAlreadyExists(Guid identityUserId) =>
        Error.Conflict(AcademyIamErrorCodes.AccountAlreadyExists, $"An Academy account already exists for Identity user '{identityUserId}'.");

    public static Error AccountNotEligible(Guid accountId) =>
        Error.Forbidden(AcademyIamErrorCodes.AccountNotEligible, $"Academy account '{accountId}' is not active or eligible.");

    public static Error MembershipNotFound(Guid membershipId) =>
        Error.NotFound(AcademyIamErrorCodes.MembershipNotFound, $"Academy membership '{membershipId}' was not found.");

    public static Error MembershipAlreadyExists(Guid accountId) =>
        Error.Conflict(AcademyIamErrorCodes.MembershipAlreadyExists, $"Academy account '{accountId}' already has an active or pending membership.");

    public static Error MembershipNotEligible(Guid membershipId) =>
        Error.Forbidden(AcademyIamErrorCodes.MembershipNotEligible, $"Academy membership '{membershipId}' is not active or eligible.");

    public static Error PermissionNotFound(string codeOrId) =>
        Error.NotFound(AcademyIamErrorCodes.PermissionNotFound, $"Academy permission '{codeOrId}' was not found.");

    public static Error PermissionInactive(string code) =>
        Error.Conflict(AcademyIamErrorCodes.PermissionInactive, $"Academy permission '{code}' is inactive.");

    public static Error RoleNotFound(Guid roleId) =>
        Error.NotFound(AcademyIamErrorCodes.RoleNotFound, $"Academy role '{roleId}' was not found.");

    public static Error RoleCodeAlreadyExists(string code) =>
        Error.Conflict(AcademyIamErrorCodes.RoleCodeAlreadyExists, $"Academy role with code '{code}' already exists in this Academy.");

    public static Error RoleInactive(Guid roleId) =>
        Error.Conflict(AcademyIamErrorCodes.RoleInactive, $"Academy role '{roleId}' is inactive.");

    public static Error BranchNotInAcademy(Guid branchId, Guid academyId) =>
        Error.Forbidden(AcademyIamErrorCodes.BranchNotInAcademy, $"Branch '{branchId}' does not belong to Academy '{academyId}' or is unavailable.");

    public static Error RoleAssignmentNotFound(Guid assignmentId) =>
        Error.NotFound(AcademyIamErrorCodes.RoleAssignmentNotFound, $"Academy role assignment '{assignmentId}' was not found.");

    public static Error DelegationNotFound(Guid delegationId) =>
        Error.NotFound(AcademyIamErrorCodes.DelegationNotFound, $"Academy authorization delegation '{delegationId}' was not found.");

    public static Error DelegationRequired(string reason) =>
        Error.Forbidden(AcademyIamErrorCodes.DelegationRequired, reason);

    public static Error AcademyNotFound(Guid academyId) =>
        Error.NotFound(AcademyIamErrorCodes.AcademyNotFound, $"Academy '{academyId}' was not found.");

    public static Error OwnershipViolation(string message) =>
        Error.Forbidden(AcademyIamErrorCodes.OwnershipViolation, message);

    public static Error DomainRuleViolation(string message) =>
        Error.Conflict(AcademyIamErrorCodes.DomainRuleViolation, message);
}
