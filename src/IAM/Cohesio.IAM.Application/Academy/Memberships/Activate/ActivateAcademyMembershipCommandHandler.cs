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

namespace Cohesio.IAM.Application.Academy.Memberships.Activate;

/// <summary>Handles <see cref="ActivateAcademyMembershipCommand"/> after verifying the linked Academy account is active.</summary>
public sealed class ActivateAcademyMembershipCommandHandler(
    IAcademyAccountRepository accountRepository,
    IAcademyMembershipRepository membershipRepository,
    IAcademyIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<ActivateAcademyMembershipCommand>
{
    /// <summary>Activates the pending Academy membership and commits via unit of work.</summary>
    public async Task<Result> Handle(ActivateAcademyMembershipCommand request, CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var membership = await membershipRepository.GetByIdAsync(new AcademyMembershipId(request.MembershipId), cancellationToken);
        if (membership is null || membership.AcademyId != request.AcademyId)
            return Result.Failure(AcademyIamErrors.MembershipNotFound(request.MembershipId));

        var account = await accountRepository.GetByIdAsync(membership.AcademyAccountId, cancellationToken);
        if (account is null || !account.IsEligibleForAuthentication)
            return Result.Failure(AcademyIamErrors.AccountNotEligible(membership.AcademyAccountId.Value));

        try
        {
            membership.Activate(clock.UtcNow, actorResult.Value);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(AcademyIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
