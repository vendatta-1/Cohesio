using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Errors;
using Cohesio.IAM.Domain.Platform.Delegations;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.RoleAssignments;
using Cohesio.IAM.Domain.Platform.Roles;
using Cohesio.IAM.Domain.Platform.Scopes;

namespace Cohesio.IAM.Application.Platform.RoleAssignments.Assign;

public sealed class AssignPlatformRoleCommandHandler(
    IPlatformOperatorRepository operatorRepository,
    IPlatformRoleRepository roleRepository,
    IPlatformRoleAssignmentRepository assignmentRepository,
    IPlatformAuthorizationDelegationRepository delegationRepository,
    IPlatformIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<AssignPlatformRoleCommand, Guid>
{
    public async Task<Result<Guid>> Handle(AssignPlatformRoleCommand request, CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Result.Failure<Guid>(actorResult.Error);

        var actor = actorResult.Value;
        var targetOperatorId = new PlatformOperatorId(request.TargetOperatorId);
        var roleId = new PlatformRoleId(request.RoleId);

        var targetOperator = await operatorRepository.GetByIdAsync(targetOperatorId, cancellationToken);
        if (targetOperator is null)
            return Result.Failure<Guid>(PlatformIamErrors.OperatorNotFound(request.TargetOperatorId));

        if (targetOperator.Status == PlatformOperatorStatus.Deactivated)
            return Result.Failure<Guid>(PlatformIamErrors.OperatorNotEligible(request.TargetOperatorId));

        var role = await roleRepository.GetByIdAsync(roleId, cancellationToken);
        if (role is null)
            return Result.Failure<Guid>(PlatformIamErrors.RoleNotFound(request.RoleId));

        if (!role.IsActive)
            return Result.Failure<Guid>(PlatformIamErrors.RoleInactive(request.RoleId));

        try
        {
            var nowUtc = clock.UtcNow;
            var scope = PlatformScope.Create(request.ScopeType, request.ScopeId);
            var effectiveFromUtc = request.EffectiveFromUtc ?? nowUtc;

            PlatformOperatorId? assigningOperatorId = request.AssigningOperatorId.HasValue
                ? new PlatformOperatorId(request.AssigningOperatorId.Value)
                : null;

            PlatformAuthorizationDelegationId? matchedDelegationId = null;

            if (actor.ActorType == ActorType.Human)
            {
                if (!assigningOperatorId.HasValue)
                {
                    return Result.Failure<Guid>(PlatformIamErrors.DelegationRequired(
                        "Human role assignments require an assigning operator identity and active delegation."));
                }

                var assigningOperator = await operatorRepository.GetByIdAsync(assigningOperatorId.Value, cancellationToken);
                if (assigningOperator is null || !assigningOperator.IsEligibleForAuthorization)
                {
                    return Result.Failure<Guid>(PlatformIamErrors.OperatorNotEligible(assigningOperatorId.Value.Value));
                }

                var delegations = await delegationRepository.GetByDelegateOperatorIdAsync(
                    assigningOperatorId.Value,
                    cancellationToken);

                var matchingDelegation = delegations.FirstOrDefault(d => d.CanDelegate(roleId, scope, nowUtc));
                if (matchingDelegation is null)
                {
                    return Result.Failure<Guid>(PlatformIamErrors.DelegationRequired(
                        $"Operator '{assigningOperatorId.Value.Value}' has no active delegation to assign role '{role.Code}' at scope '{scope.ScopeType}'."));
                }

                matchedDelegationId = matchingDelegation.Id;
            }

            var assignmentId = PlatformRoleAssignmentId.New();
            var assignment = PlatformRoleAssignment.Create(
                assignmentId,
                targetOperatorId,
                roleId,
                scope,
                nowUtc,
                effectiveFromUtc,
                request.EffectiveUntilUtc,
                actor,
                assigningOperatorId,
                matchedDelegationId,
                request.ActivateImmediately);

            await assignmentRepository.AddAsync(assignment, cancellationToken);
            var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
            if (saveResult.IsFailure)
                return Result.Failure<Guid>(saveResult.Error);

            return Result.Success(assignmentId.Value);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure<Guid>(PlatformIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
