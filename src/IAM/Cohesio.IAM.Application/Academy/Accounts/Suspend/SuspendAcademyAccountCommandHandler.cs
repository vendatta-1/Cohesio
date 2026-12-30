using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Errors;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Domain.Academy.Accounts;

namespace Cohesio.IAM.Application.Academy.Accounts.Suspend;

/// <summary>
/// Handles <see cref="SuspendAcademyAccountCommand"/> by transitioning an Active or Locked account to Suspended
/// and immediately revoking all active access tokens for that Academy account.
/// </summary>
public sealed class SuspendAcademyAccountCommandHandler(
    IAcademyAccountRepository accountRepository,
    IAcademyIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock,
    ITokenRevocationStore? tokenRevocationStore = null) : ICommandHandler<SuspendAcademyAccountCommand>
{
    private static readonly TimeSpan RevocationWindow = TimeSpan.FromHours(1);

    /// <summary>Suspends the target Academy account, persists the state change, and revokes active access tokens.</summary>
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
            var now = clock.UtcNow;
            account.Suspend(now, actorResult.Value);
            var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
            if (saveResult.IsSuccess && tokenRevocationStore is not null)
            {
                await tokenRevocationStore.RevokeAllForActorAsync(
                    IdentityContext.Academy,
                    account.Id.Value,
                    now,
                    RevocationWindow,
                    cancellationToken);
            }

            return saveResult;
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(AcademyIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
