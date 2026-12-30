using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Billing.Domain;

namespace Cohesio.Billing.Application.Abstractions;

/// <summary>Persistence repository contract for Subscription &amp; Billing.</summary>
public interface IBillingRepository
{
    Task<bool> PlanCodeExistsAsync(string normalizedCode, CancellationToken ct = default);
    Task<bool> PlanExistsAsync(Guid planId, CancellationToken ct = default);
    Task<IReadOnlyList<Plan>> ListActivePlansAsync(CancellationToken ct = default);
    Task<IReadOnlyList<PlanVersion>> ListCurrentPlanVersionsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<PlanVersion>> ListPlanVersionsAsync(Guid planId, CancellationToken ct = default);
    Task<PlanVersion?> GetPlanVersionByIdAsync(Guid versionId, CancellationToken ct = default);
    Task AddPlanAsync(Plan plan, CancellationToken ct = default);
    Task AddPlanVersionAsync(PlanVersion version, CancellationToken ct = default);

    Task<Subscription?> GetActiveSubscriptionAsync(Guid tenantId, CancellationToken ct = default);
    Task<Subscription?> GetLatestSubscriptionAsync(Guid tenantId, CancellationToken ct = default);
    Task AddSubscriptionAsync(Subscription subscription, CancellationToken ct = default);

    Task<IReadOnlyList<BillingRecord>> ListInvoicesAsync(Guid tenantId, CancellationToken ct = default);
    Task<BillingRecord?> GetInvoiceAsync(Guid invoiceId, Guid tenantId, CancellationToken ct = default);
    Task AddInvoiceAsync(BillingRecord invoice, CancellationToken ct = default);
    Task AddPaymentAsync(Payment payment, CancellationToken ct = default);
}
