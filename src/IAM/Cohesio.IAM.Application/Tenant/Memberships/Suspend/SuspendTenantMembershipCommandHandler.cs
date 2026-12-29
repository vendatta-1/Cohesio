using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Domain.Tenant.Memberships;

namespace Cohesio.IAM.Application.Tenant.Memberships.Suspend;

public sealed class SuspendTenantMembershipCommandHandler(
    ITenantMembershipRepository membershipRepository,
    ITenantIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<SuspendTenantMembershipCommand>
{
    public async Task<Result> Handle(SuspendTenantMembershipCommand request, CancellationToken cancellationToken)
    {
        var membership = await membershipRepository.GetByIdAsync(new TenantMembershipId(request.MembershipId), cancellationToken);
        if (membership is null)
            return Result.Failure(TenantIamErrors.MembershipNotFound(request.MembershipId));

        var actorResult = TenantActorGuard.RequireControlPlaneActor(currentActor, membership.TenantId);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        try
        {
            membership.Suspend(clock.UtcNow, actorResult.Value);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(TenantIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
