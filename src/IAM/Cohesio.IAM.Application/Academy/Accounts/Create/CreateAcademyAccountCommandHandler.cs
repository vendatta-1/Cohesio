using System;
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

namespace Cohesio.IAM.Application.Academy.Accounts.Create;

/// <summary>Handles <see cref="CreateAcademyAccountCommand"/> by creating a PendingActivation Academy account.</summary>
public sealed class CreateAcademyAccountCommandHandler(
    IAcademyAccountRepository accountRepository,
    IAcademyIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<CreateAcademyAccountCommand, Guid>
{
    /// <summary>Creates and persists a new Academy-local account strictly inside the resolved Academy context.</summary>
    public async Task<Result<Guid>> Handle(CreateAcademyAccountCommand request, CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Result.Failure<Guid>(actorResult.Error);

        var identityUserId = new AcademyIdentityUserId(request.IdentityUserId);
        if (await accountRepository.ExistsByIdentityUserIdAsync(identityUserId, cancellationToken))
            return Result.Failure<Guid>(AcademyIamErrors.AccountAlreadyExists(request.IdentityUserId));

        try
        {
            var accountId = AcademyAccountId.New();
            var account = AcademyAccount.Create(
                accountId,
                request.AcademyId,
                identityUserId,
                request.LoginIdentifier,
                request.Email,
                clock.UtcNow,
                actorResult.Value);

            await accountRepository.AddAsync(account, cancellationToken);
            var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
            if (saveResult.IsFailure)
                return Result.Failure<Guid>(saveResult.Error);

            return Result.Success(accountId.Value);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure<Guid>(AcademyIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
