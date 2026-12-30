using System;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Tenancy.Application.Errors;

/// <summary>Standardized Result error factories for Tenancy use cases.</summary>
public static class TenancyErrors
{
    public static Error ActorRequired() =>
        Error.Unauthorized(new TenancyErrorCode("Tenancy.ActorRequired"), "An authenticated actor is required.");

    public static Error TenantNotFound(Guid id) =>
        Error.NotFound(new TenancyErrorCode("Tenancy.TenantNotFound"), $"Tenant '{id}' was not found.");

    public static Error TenantNameExists(string name) =>
        Error.Conflict(new TenancyErrorCode("Tenancy.TenantNameExists"), $"Tenant '{name}' already exists.");

    public static Error AcademyNotFound(Guid id) =>
        Error.NotFound(new TenancyErrorCode("Tenancy.AcademyNotFound"), $"Academy '{id}' was not found.");

    public static Error HostnameExists(string hostname) =>
        Error.Conflict(new TenancyErrorCode("Tenancy.HostnameExists"), $"Hostname '{hostname}' is already registered.");

    public static Error DomainNotFound(string hostname) =>
        Error.NotFound(new TenancyErrorCode("Tenancy.DomainNotFound"), $"No active Academy matches hostname '{hostname}'.");

    public static Error PlanLimitExceeded(string detail) =>
        Error.Forbidden(new TenancyErrorCode("Tenancy.PlanLimitExceeded"), detail);

    public static Error DomainRuleViolation(string message) =>
        Error.Validation(new TenancyErrorCode("Tenancy.DomainRuleViolation"), message);
}
