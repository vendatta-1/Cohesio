using System;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Platform.Errors;

/// <summary>
/// Stable, module-owned error factories for Platform IAM.
/// </summary>
public static class PlatformIamErrors
{
    public static Error ActorRequired() =>
        Error.Unauthorized(PlatformIamErrorCodes.ActorRequired, "An authenticated Platform actor is required.");

    public static Error InvalidActorContext() =>
        Error.Forbidden(PlatformIamErrorCodes.InvalidActorContext, "This operation requires a Platform-context actor.");

    public static Error OperatorNotFound(Guid operatorId) =>
        Error.NotFound(PlatformIamErrorCodes.OperatorNotFound, $"Platform Operator '{operatorId}' was not found.");

    public static Error OperatorAlreadyExists(Guid identityUserId) =>
        Error.Conflict(PlatformIamErrorCodes.OperatorAlreadyExists, $"A Platform Operator already exists for Identity User '{identityUserId}'.");

    public static Error OperatorNotEligible(Guid operatorId) =>
        Error.Forbidden(PlatformIamErrorCodes.OperatorNotEligible, $"Platform Operator '{operatorId}' is not active or eligible.");

    public static Error PermissionNotFound(string codeOrId) =>
        Error.NotFound(PlatformIamErrorCodes.PermissionNotFound, $"Platform Permission '{codeOrId}' was not found.");

    public static Error PermissionInactive(string code) =>
        Error.Conflict(PlatformIamErrorCodes.PermissionInactive, $"Platform Permission '{code}' is not active.");

    public static Error RoleNotFound(Guid roleId) =>
        Error.NotFound(PlatformIamErrorCodes.RoleNotFound, $"Platform Role '{roleId}' was not found.");

    public static Error RoleCodeAlreadyExists(string code) =>
        Error.Conflict(PlatformIamErrorCodes.RoleCodeAlreadyExists, $"Platform Role with code '{code}' already exists.");

    public static Error RoleInactive(Guid roleId) =>
        Error.Conflict(PlatformIamErrorCodes.RoleInactive, $"Platform Role '{roleId}' is inactive and cannot be assigned.");

    public static Error RoleAssignmentNotFound(Guid assignmentId) =>
        Error.NotFound(PlatformIamErrorCodes.RoleAssignmentNotFound, $"Platform Role Assignment '{assignmentId}' was not found.");

    public static Error DelegationNotFound(Guid delegationId) =>
        Error.NotFound(PlatformIamErrorCodes.DelegationNotFound, $"Platform Authorization Delegation '{delegationId}' was not found.");

    public static Error DelegationRequired(string reason) =>
        Error.Forbidden(PlatformIamErrorCodes.DelegationRequired, reason);

    public static Error DomainRuleViolation(string message) =>
        Error.Conflict(PlatformIamErrorCodes.DomainRuleViolation, message);

    public static Error AccessDenied(string reason) =>
        Error.Forbidden(PlatformIamErrorCodes.AccessDenied, reason);
}
