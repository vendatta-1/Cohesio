using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Errors;
using Cohesio.IAM.Domain.Academy.Memberships;

namespace Cohesio.IAM.Application.Academy.Memberships.Revoke;

/// <summary>Handles <see cref="RevokeAcademyMembershipCommand"/> by permanently revoking the membership.</summary>
public sealed class RevokeAcademyMembershipCommandHandler(
    IAcademyMembershipRepository membershipRepository,
    IAcademyIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<RevokeAcademyMembershipCommand>
{
    /// <summary>Revokes the Academy membership and commits via unit of work.</summary>
    public async Task<Result> Handle(RevokeAcademyMembershipCommand request, CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var membership = await membershipRepository.GetByIdAsync(new AcademyMembershipId(request.MembershipId), cancellationToken);
        if (membership is null || membership.AcademyId != request.AcademyId)
            return Result.Failure(AcademyIamErrors.MembershipNotFound(request.MembershipId));

        try
        {
            membership.Revoke(clock.UtcNow, actorResult.Value, request.Reason);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(AcademyIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
