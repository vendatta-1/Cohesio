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

namespace Cohesio.IAM.Application.Tenant.Accounts.Create;

public sealed class CreateTenantAccountCommandHandler(
    ITenantAccountRepository accountRepository,
    ITenantIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<CreateTenantAccountCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateTenantAccountCommand request, CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireControlPlaneActor(currentActor);
        if (actorResult.IsFailure)
            return Result.Failure<Guid>(actorResult.Error);

        var identityUserId = new TenantIdentityUserId(request.IdentityUserId);
        if (await accountRepository.ExistsByIdentityUserIdAsync(identityUserId, cancellationToken))
            return Result.Failure<Guid>(TenantIamErrors.AccountAlreadyExists(request.IdentityUserId));

        try
        {
            var accountId = TenantAccountId.New();
            var account = TenantAccount.Create(
                accountId,
                identityUserId,
                request.DisplayName,
                request.ContactEmail,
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
            return Result.Failure<Guid>(TenantIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
