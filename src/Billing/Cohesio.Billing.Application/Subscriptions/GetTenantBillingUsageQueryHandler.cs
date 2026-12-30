using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Billing.Application.Abstractions;
using Cohesio.Billing.Application.Errors;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Billing.Application.Subscriptions;

/// <summary>Handles <see cref="GetTenantBillingUsageQuery"/> by combining Billing limits with live usage counts.</summary>
public sealed class GetTenantBillingUsageQueryHandler(
    IBillingRepository repository,
    ICurrentActor currentActor,
    ITenantUsageProvider? usageProvider = null) : IQueryHandler<GetTenantBillingUsageQuery, TenantBillingUsageDto>
{
    /// <summary>Computes used and remaining Academies, Branches, and Accounts against the Tenant's active subscription plan.</summary>
    public async Task<Result<TenantBillingUsageDto>> Handle(
        GetTenantBillingUsageQuery request,
        CancellationToken cancellationToken)
    {
        var tenantId = currentActor.Actor?.ContextId;
        if (!tenantId.HasValue)
            return Result.Failure<TenantBillingUsageDto>(BillingErrors.TenantContextRequired());

        var sub = await repository.GetLatestSubscriptionAsync(tenantId.Value, cancellationToken);
        var version = sub is not null
            ? await repository.GetPlanVersionByIdAsync(sub.CurrentPlanVersionId, cancellationToken)
            : null;
        var plans = version is not null
            ? await repository.ListActivePlansAsync(cancellationToken)
            : Array.Empty<Domain.Plan>();
        var plan = version is not null ? plans.FirstOrDefault(p => p.Id == version.PlanId) : null;

        var usage = usageProvider is not null
            ? await usageProvider.GetUsageAsync(tenantId.Value, cancellationToken)
            : new TenantResourceUsage(0, 0, new Dictionary<Guid, int>(), 0, 0);

        int? remainingAcademies = version is not null
            ? Math.Max(0, version.MaxAcademies - usage.AcademiesCount)
            : null;
        int? remainingAccounts = version is not null
            ? Math.Max(0, version.MaxUsers - usage.TotalAccountsCount)
            : null;

        return Result.Success(new TenantBillingUsageDto(
            tenantId.Value,
            sub?.Id,
            version?.Id,
            plan?.Code,
            plan?.Name,
            sub?.Status,
            version?.Price,
            version?.Currency,
            version?.BillingInterval,
            sub?.CurrentPeriodEndUtc,
            usage.AcademiesCount,
            version?.MaxAcademies,
            remainingAcademies,
            usage.TotalBranchesCount,
            version?.MaxBranchesPerAcademy,
            usage.BranchesPerAcademy,
            usage.TenantAccountsCount,
            usage.AcademyAccountsCount,
            usage.TotalAccountsCount,
            version?.MaxUsers,
            remainingAccounts));
    }
}
