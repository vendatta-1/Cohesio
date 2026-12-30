using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Billing.Application.Abstractions;
using Cohesio.Billing.Application.Errors;
using Cohesio.Billing.Domain;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Billing.Application.Subscriptions;

/// <summary>Handles <see cref="SubscribeTenantCommand"/> and emits the corresponding BillingRecord.</summary>
public sealed class SubscribeTenantCommandHandler(
    IBillingRepository repository,
    IBillingUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<SubscribeTenantCommand, Guid>
{
    public async Task<Result<Guid>> Handle(SubscribeTenantCommand request, CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<Guid>(BillingErrors.ActorRequired());
        if (!actor.ContextId.HasValue)
            return Result.Failure<Guid>(BillingErrors.TenantContextRequired());

        var version = await repository.GetPlanVersionByIdAsync(request.PlanVersionId, cancellationToken);
        if (version is null)
            return Result.Failure<Guid>(BillingErrors.PlanVersionNotFound(request.PlanVersionId));

        var tenantId = actor.ContextId.Value;
        var now = clock.UtcNow;
        var existing = await repository.GetActiveSubscriptionAsync(tenantId, cancellationToken);

        Subscription subscription;
        if (existing is null)
        {
            subscription = Subscription.Create(Guid.NewGuid(), tenantId, version.Id, version.BillingInterval, now, actor, request.StartAsTrial);
            await repository.AddSubscriptionAsync(subscription, cancellationToken);
        }
        else
        {
            existing.ChangePlanVersion(version.Id, version.BillingInterval, now, actor);
            subscription = existing;
        }

        var invoice = BillingRecord.Create(Guid.NewGuid(), tenantId, subscription.Id, version.Price, version.Currency, now, actor);
        await repository.AddInvoiceAsync(invoice, cancellationToken);

        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(subscription.Id);
    }
}
