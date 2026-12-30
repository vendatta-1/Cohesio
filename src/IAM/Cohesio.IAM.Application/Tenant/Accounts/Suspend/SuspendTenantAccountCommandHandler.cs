using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Domain.Tenant.Accounts;

namespace Cohesio.IAM.Application.Tenant.Accounts.Suspend;

/// <summary>
/// Handles <see cref="SuspendTenantAccountCommand"/> by transitioning an active Tenant account to Suspended
/// without deleting its Tenant memberships or historical records, and immediately revoking active access tokens.
/// </summary>
public sealed class SuspendTenantAccountCommandHandler(
    ITenantAccountRepository accountRepository,
    ITenantIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock,
    ITokenRevocationStore? tokenRevocationStore = null) : ICommandHandler<SuspendTenantAccountCommand>
{
    private static readonly TimeSpan RevocationWindow = TimeSpan.FromHours(1);

    /// <summary>Executes the account suspension use case, persists changes, and revokes active access tokens.</summary>
    public async Task<Result> Handle(SuspendTenantAccountCommand request, CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireControlPlaneActor(currentActor);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var account = await accountRepository.GetByIdAsync(new TenantAccountId(request.AccountId), cancellationToken);
        if (account is null)
            return Result.Failure(TenantIamErrors.AccountNotFound(request.AccountId));

        try
        {
            var now = clock.UtcNow;
            account.Suspend(now, actorResult.Value);
            var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
            if (saveResult.IsSuccess && tokenRevocationStore is not null)
            {
                await tokenRevocationStore.RevokeAllForActorAsync(
                    IdentityContext.Tenant,
                    account.Id.Value,
                    now,
                    RevocationWindow,
                    cancellationToken);
            }

            return saveResult;
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(TenantIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
