using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Billing.Application.Abstractions;
using Cohesio.Billing.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Billing.Infrastructure.Persistence;

/// <summary>EF Core implementation of <see cref="IBillingRepository"/>.</summary>
public sealed class BillingRepository(BillingDbContext db) : IBillingRepository
{
    public Task<bool> PlanCodeExistsAsync(string normalizedCode, CancellationToken ct = default) =>
        db.Plans.AnyAsync(p => p.Code == normalizedCode, ct);

    public Task<bool> PlanExistsAsync(Guid planId, CancellationToken ct = default) =>
        db.Plans.AnyAsync(p => p.Id == planId, ct);

    public async Task<IReadOnlyList<Plan>> ListActivePlansAsync(CancellationToken ct = default) =>
        await db.Plans.AsNoTracking().Where(p => p.Status == PlanStatus.Active).OrderBy(p => p.Name).ToListAsync(ct);

    public async Task<IReadOnlyList<PlanVersion>> ListCurrentPlanVersionsAsync(CancellationToken ct = default) =>
        await db.PlanVersions.AsNoTracking().Where(v => v.IsCurrent).ToListAsync(ct);

    public async Task<IReadOnlyList<PlanVersion>> ListPlanVersionsAsync(Guid planId, CancellationToken ct = default) =>
        await db.PlanVersions.Where(v => v.PlanId == planId).ToListAsync(ct);

    public Task<PlanVersion?> GetPlanVersionByIdAsync(Guid versionId, CancellationToken ct = default) =>
        db.PlanVersions.AsNoTracking().FirstOrDefaultAsync(v => v.Id == versionId, ct);

    public Task AddPlanAsync(Plan plan, CancellationToken ct = default)
    {
        db.Plans.Add(plan);
        return Task.CompletedTask;
    }

    public Task AddPlanVersionAsync(PlanVersion version, CancellationToken ct = default)
    {
        db.PlanVersions.Add(version);
        return Task.CompletedTask;
    }

    public Task<Subscription?> GetActiveSubscriptionAsync(Guid tenantId, CancellationToken ct = default) =>
        db.Subscriptions.FirstOrDefaultAsync(
            s => s.TenantId == tenantId && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trialing),
            ct);

    public Task<Subscription?> GetLatestSubscriptionAsync(Guid tenantId, CancellationToken ct = default) =>
        db.Subscriptions.AsNoTracking()
            .Where(s => s.TenantId == tenantId)
            .OrderByDescending(s => s.StartedAtUtc)
            .FirstOrDefaultAsync(ct);

    public Task AddSubscriptionAsync(Subscription subscription, CancellationToken ct = default)
    {
        db.Subscriptions.Add(subscription);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<BillingRecord>> ListInvoicesAsync(Guid tenantId, CancellationToken ct = default) =>
        await db.BillingRecords.AsNoTracking().Where(b => b.TenantId == tenantId).OrderByDescending(b => b.IssuedAtUtc).ToListAsync(ct);

    public Task<BillingRecord?> GetInvoiceAsync(Guid invoiceId, Guid tenantId, CancellationToken ct = default) =>
        db.BillingRecords.FirstOrDefaultAsync(b => b.Id == invoiceId && b.TenantId == tenantId, ct);

    public Task AddInvoiceAsync(BillingRecord invoice, CancellationToken ct = default)
    {
        db.BillingRecords.Add(invoice);
        return Task.CompletedTask;
    }

    public Task AddPaymentAsync(Payment payment, CancellationToken ct = default)
    {
        db.Payments.Add(payment);
        return Task.CompletedTask;
    }
}
