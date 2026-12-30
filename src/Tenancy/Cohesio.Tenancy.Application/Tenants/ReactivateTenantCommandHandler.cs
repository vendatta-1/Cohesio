using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.Tenancy.Application.Abstractions;
using Cohesio.Tenancy.Application.Errors;

namespace Cohesio.Tenancy.Application.Tenants;

/// <summary>Handles <see cref="ReactivateTenantCommand"/>.</summary>
public sealed class ReactivateTenantCommandHandler(
    ITenancyRepository repository,
    ITenancyUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<ReactivateTenantCommand>
{
    public async Task<Result> Handle(ReactivateTenantCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure(TenancyErrors.ActorRequired());

        var tenant = await repository.GetTenantByIdAsync(request.TenantId, cancellationToken);
        if (tenant is null)
            return Result.Failure(TenancyErrors.TenantNotFound(request.TenantId));

        try
        {
            tenant.Reactivate(clock.UtcNow, currentActor.Actor);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(TenancyErrors.DomainRuleViolation(ex.Message));
        }
    }
}
