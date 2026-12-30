using System;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Billing.Application.Errors;

/// <summary>Standardized Result error factories for Subscription &amp; Billing use cases.</summary>
public static class BillingErrors
{
    public static Error ActorRequired() =>
        Error.Unauthorized(new BillingErrorCode("Billing.ActorRequired"), "An authenticated actor is required.");

    public static Error TenantContextRequired() =>
        Error.Validation(new BillingErrorCode("Billing.TenantContextRequired"), "Tenant context is required.");

    public static Error PlanCodeExists(string code) =>
        Error.Conflict(new BillingErrorCode("Billing.PlanCodeExists"), $"Plan code '{code}' already exists.");

    public static Error PlanNotFound(Guid id) =>
        Error.NotFound(new BillingErrorCode("Billing.PlanNotFound"), $"Plan '{id}' was not found.");

    public static Error PlanVersionNotFound(Guid id) =>
        Error.NotFound(new BillingErrorCode("Billing.PlanVersionNotFound"), $"PlanVersion '{id}' was not found.");

    public static Error SubscriptionNotFound() =>
        Error.NotFound(new BillingErrorCode("Billing.SubscriptionNotFound"), "No subscription was found for the active Tenant.");

    public static Error InvoiceNotFound(Guid id) =>
        Error.NotFound(new BillingErrorCode("Billing.InvoiceNotFound"), $"Billing record '{id}' was not found.");

    public static Error InvoiceAlreadyPaid() =>
        Error.Conflict(new BillingErrorCode("Billing.AlreadyPaid"), "Billing record is already paid.");
}
