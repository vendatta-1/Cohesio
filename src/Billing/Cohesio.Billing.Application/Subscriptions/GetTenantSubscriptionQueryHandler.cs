using System.Threading;
using System.Threading.Tasks;
using Cohesio.Billing.Application.Abstractions;
using Cohesio.Billing.Application.Errors;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Billing.Application.Subscriptions;

/// <summary>Handles <see cref="GetTenantSubscriptionQuery"/>.</summary>
public sealed class GetTenantSubscriptionQueryHandler(
    IBillingRepository repository,
    ICurrentActor currentActor) : IQueryHandler<GetTenantSubscriptionQuery, TenantSubscriptionDto>
{
    public async Task<Result<TenantSubscriptionDto>> Handle(GetTenantSubscriptionQuery request, CancellationToken cancellationToken)
    {
        var tenantId = currentActor.Actor?.ContextId;
        if (!tenantId.HasValue)
            return Result.Failure<TenantSubscriptionDto>(BillingErrors.TenantContextRequired());

        var sub = await repository.GetLatestSubscriptionAsync(tenantId.Value, cancellationToken);
        if (sub is null)
            return Result.Failure<TenantSubscriptionDto>(BillingErrors.SubscriptionNotFound());

        var version = await repository.GetPlanVersionByIdAsync(sub.CurrentPlanVersionId, cancellationToken);
        return Result.Success(new TenantSubscriptionDto(
            sub.Id,
            sub.TenantId,
            sub.CurrentPlanVersionId,
            sub.Status,
            sub.CurrentPeriodStartUtc,
            sub.CurrentPeriodEndUtc,
            version?.Price,
            version?.Currency,
            version?.MaxAcademies,
            version?.MaxBranchesPerAcademy,
            version?.MaxUsers));
    }
}
