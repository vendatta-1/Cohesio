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

namespace Cohesio.IAM.Application.Tenant.Accounts.Deactivate;

/// <summary>
/// Handles <see cref="DeactivateTenantAccountCommand"/> by permanently disabling a Tenant account while preserving audit history.
/// </summary>
public sealed class DeactivateTenantAccountCommandHandler(
    ITenantAccountRepository accountRepository,
    ITenantIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<DeactivateTenantAccountCommand>
{
    /// <summary>Deactivates the target Tenant account and persists the transition.</summary>
    public async Task<Result> Handle(DeactivateTenantAccountCommand request, CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireControlPlaneActor(currentActor);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var account = await accountRepository.GetByIdAsync(new TenantAccountId(request.AccountId), cancellationToken);
        if (account is null)
            return Result.Failure(TenantIamErrors.AccountNotFound(request.AccountId));

        try
        {
            account.Deactivate(clock.UtcNow, actorResult.Value);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(TenantIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
