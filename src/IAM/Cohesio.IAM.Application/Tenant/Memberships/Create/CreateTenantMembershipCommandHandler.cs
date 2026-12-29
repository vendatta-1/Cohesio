using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Memberships;

namespace Cohesio.IAM.Application.Tenant.Memberships.Create;

public sealed class CreateTenantMembershipCommandHandler(
    ITenantAccountRepository accountRepository,
    ITenantMembershipRepository membershipRepository,
    ITenantIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<CreateTenantMembershipCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateTenantMembershipCommand request, CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireControlPlaneActor(currentActor, request.TenantId);
        if (actorResult.IsFailure)
            return Result.Failure<Guid>(actorResult.Error);

        var accountId = new TenantAccountId(request.TenantAccountId);
        var account = await accountRepository.GetByIdAsync(accountId, cancellationToken);
        if (account is null)
            return Result.Failure<Guid>(TenantIamErrors.AccountNotFound(request.TenantAccountId));

        if (request.ActivateImmediately && !account.IsEligibleForAuthentication)
            return Result.Failure<Guid>(TenantIamErrors.AccountNotEligible(request.TenantAccountId));

        var existing = await membershipRepository.GetActiveOrPendingAsync(accountId, request.TenantId, cancellationToken);
        if (existing is not null)
            return Result.Failure<Guid>(TenantIamErrors.MembershipAlreadyExists(request.TenantAccountId, request.TenantId));

        try
        {
            var membershipId = TenantMembershipId.New();
            var membership = TenantMembership.Create(
                membershipId,
                accountId,
                request.TenantId,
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
            return Result.Failure<Guid>(TenantIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
