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

namespace Cohesio.Billing.Application.Invoices;

/// <summary>Handles <see cref="RecordPaymentCommand"/>.</summary>
public sealed class RecordPaymentCommandHandler(
    IBillingRepository repository,
    IBillingUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<RecordPaymentCommand, Guid>
{
    public async Task<Result<Guid>> Handle(RecordPaymentCommand request, CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<Guid>(BillingErrors.ActorRequired());
        if (!actor.ContextId.HasValue)
            return Result.Failure<Guid>(BillingErrors.TenantContextRequired());

        var invoice = await repository.GetInvoiceAsync(request.BillingRecordId, actor.ContextId.Value, cancellationToken);
        if (invoice is null)
            return Result.Failure<Guid>(BillingErrors.InvoiceNotFound(request.BillingRecordId));
        if (invoice.Status == BillingRecordStatus.Paid)
            return Result.Failure<Guid>(BillingErrors.InvoiceAlreadyPaid());

        var now = clock.UtcNow;
        var payment = Payment.CreateConfirmed(Guid.NewGuid(), actor.ContextId.Value, invoice.SubscriptionId, invoice.Id, invoice.Amount, invoice.Currency, request.Provider, request.ProviderReference ?? string.Empty, now, actor);
        invoice.MarkPaid(now, actor);

        await repository.AddPaymentAsync(payment, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(payment.Id);
    }
}
