using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Errors;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Platform.Roles;

namespace Cohesio.IAM.Application.Platform.Roles.AddPermission;

public sealed class AddPermissionToPlatformRoleCommandHandler(
    IPlatformRoleRepository roleRepository,
    IPlatformPermissionRepository permissionRepository,
    IPlatformIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<AddPermissionToPlatformRoleCommand>
{
    public async Task<Result> Handle(AddPermissionToPlatformRoleCommand request, CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var role = await roleRepository.GetByIdAsync(new PlatformRoleId(request.RoleId), cancellationToken);
        if (role is null)
            return Result.Failure(PlatformIamErrors.RoleNotFound(request.RoleId));

        try
        {
            var permissionCode = new PlatformPermissionCode(request.PermissionCode);
            var permission = await permissionRepository.GetByCodeAsync(permissionCode, cancellationToken);
            if (permission is null)
                return Result.Failure(PlatformIamErrors.PermissionNotFound(permissionCode.Value));

            if (!permission.IsActive)
                return Result.Failure(PlatformIamErrors.PermissionInactive(permissionCode.Value));

            PlatformOperatorId? assignedByOperatorId = request.AssignedByOperatorId.HasValue
                ? new PlatformOperatorId(request.AssignedByOperatorId.Value)
                : null;

            role.AddPermission(permission, clock.UtcNow, actorResult.Value, assignedByOperatorId);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(PlatformIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
