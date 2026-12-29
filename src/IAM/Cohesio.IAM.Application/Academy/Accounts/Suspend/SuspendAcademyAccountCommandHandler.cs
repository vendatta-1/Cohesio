using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Errors;
using Cohesio.IAM.Domain.Academy.Accounts;

namespace Cohesio.IAM.Application.Academy.Accounts.Suspend;

/// <summary>Handles <see cref="SuspendAcademyAccountCommand"/> by transitioning an Active or Locked account to Suspended.</summary>
public sealed class SuspendAcademyAccountCommandHandler(
    IAcademyAccountRepository accountRepository,
    IAcademyIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<SuspendAcademyAccountCommand>
{
    /// <summary>Suspends the target Academy account and persists the state change.</summary>
    public async Task<Result> Handle(SuspendAcademyAccountCommand request, CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var account = await accountRepository.GetByIdAsync(new AcademyAccountId(request.AccountId), cancellationToken);
        if (account is null || account.AcademyId != request.AcademyId)
            return Result.Failure(AcademyIamErrors.AccountNotFound(request.AccountId));

        try
        {
            account.Suspend(clock.UtcNow, actorResult.Value);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(AcademyIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
