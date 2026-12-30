using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Billing.Application.Abstractions;
using Cohesio.Billing.Application.Errors;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.Billing.Application.Invoices;

/// <summary>Handles <see cref="ListTenantInvoicesQuery"/>.</summary>
public sealed class ListTenantInvoicesQueryHandler(
    IBillingRepository repository,
    ICurrentActor currentActor) : IQueryHandler<ListTenantInvoicesQuery, IReadOnlyList<BillingRecordDto>>
{
    public async Task<Result<IReadOnlyList<BillingRecordDto>>> Handle(ListTenantInvoicesQuery request, CancellationToken cancellationToken)
    {
        var tenantId = currentActor.Actor?.ContextId;
        if (!tenantId.HasValue)
            return Result.Failure<IReadOnlyList<BillingRecordDto>>(BillingErrors.TenantContextRequired());

        var records = await repository.ListInvoicesAsync(tenantId.Value, cancellationToken);
        return Result.Success<IReadOnlyList<BillingRecordDto>>(records.Select(BillingRecordDto.FromEntity).ToList());
    }
}
