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
using Cohesio.IAM.Domain.Academy.Memberships;

namespace Cohesio.IAM.Application.Academy.Memberships.Create;

/// <summary>Handles <see cref="CreateAcademyMembershipCommand"/> enforcing one membership per Academy account.</summary>
public sealed class CreateAcademyMembershipCommandHandler(
    IAcademyAccountRepository accountRepository,
    IAcademyMembershipRepository membershipRepository,
    IAcademyIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<CreateAcademyMembershipCommand, Guid>
{
    /// <summary>Creates and persists a new Academy membership after verifying account ownership and uniqueness.</summary>
    public async Task<Result<Guid>> Handle(CreateAcademyMembershipCommand request, CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Result.Failure<Guid>(actorResult.Error);

        var accountId = new AcademyAccountId(request.AcademyAccountId);
        var account = await accountRepository.GetByIdAsync(accountId, cancellationToken);
        if (account is null || account.AcademyId != request.AcademyId)
            return Result.Failure<Guid>(AcademyIamErrors.AccountNotFound(request.AcademyAccountId));

        if (request.ActivateImmediately && !account.IsEligibleForAuthentication)
            return Result.Failure<Guid>(AcademyIamErrors.AccountNotEligible(request.AcademyAccountId));

        var existing = await membershipRepository.GetByAccountIdAsync(accountId, cancellationToken);
        if (existing is not null && existing.Status != AcademyMembershipStatus.Revoked)
            return Result.Failure<Guid>(AcademyIamErrors.MembershipAlreadyExists(request.AcademyAccountId));

        try
        {
            var membershipId = AcademyMembershipId.New();
            var membership = AcademyMembership.Create(
                membershipId,
                request.AcademyId,
                accountId,
                clock.UtcNow,
                actorResult.Value,
                request.ActivateImmediately);

            await membershipRepository.AddAsync(membership, cancellationToken);
            var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
            if (saveResult.IsFailure)
                return Result.Failure<Guid>(saveResult.Error);

            return Result.Success(membershipId.Value);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure<Guid>(AcademyIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
