using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Errors;
using Cohesio.IAM.Domain.Platform.Delegations;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Roles;
using Cohesio.IAM.Domain.Platform.Scopes;

namespace Cohesio.IAM.Application.Platform.Delegations.Create;

public sealed class CreatePlatformDelegationCommandHandler(
    IPlatformOperatorRepository operatorRepository,
    IPlatformRoleRepository roleRepository,
    IPlatformAuthorizationDelegationRepository delegationRepository,
    IPlatformIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<CreatePlatformDelegationCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreatePlatformDelegationCommand request, CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Result.Failure<Guid>(actorResult.Error);

        var delegatorId = new PlatformOperatorId(request.DelegatorOperatorId);
        var delegateId = new PlatformOperatorId(request.DelegateOperatorId);
        var roleId = new PlatformRoleId(request.AllowedRoleId);

        var delegator = await operatorRepository.GetByIdAsync(delegatorId, cancellationToken);
        if (delegator is null || !delegator.IsEligibleForAuthorization)
            return Result.Failure<Guid>(PlatformIamErrors.OperatorNotEligible(request.DelegatorOperatorId));

        var delegateOperator = await operatorRepository.GetByIdAsync(delegateId, cancellationToken);
        if (delegateOperator is null || delegateOperator.Status == PlatformOperatorStatus.Deactivated)
            return Result.Failure<Guid>(PlatformIamErrors.OperatorNotEligible(request.DelegateOperatorId));

        var role = await roleRepository.GetByIdAsync(roleId, cancellationToken);
        if (role is null)
            return Result.Failure<Guid>(PlatformIamErrors.RoleNotFound(request.AllowedRoleId));

        if (!role.IsActive)
            return Result.Failure<Guid>(PlatformIamErrors.RoleInactive(request.AllowedRoleId));

        try
        {
            var nowUtc = clock.UtcNow;
            var scope = PlatformScope.Create(request.ScopeType, request.ScopeId);
            var delegationId = PlatformAuthorizationDelegationId.New();

            var delegation = PlatformAuthorizationDelegation.Create(
                delegationId,
                delegatorId,
                delegateId,
                roleId,
                scope,
                nowUtc,
                request.EffectiveFromUtc ?? nowUtc,
                request.EffectiveUntilUtc,
                actorResult.Value,
                request.ActivateImmediately);

            await delegationRepository.AddAsync(delegation, cancellationToken);
            var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
            if (saveResult.IsFailure)
                return Result.Failure<Guid>(saveResult.Error);

            return Result.Success(delegationId.Value);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure<Guid>(PlatformIamErrors.DomainRuleViolation(ex.Message));
        }
    }

    
}
