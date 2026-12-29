using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Errors;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Platform.Roles;

namespace Cohesio.IAM.Application.Platform.Roles.RemovePermission;

public sealed class RemovePermissionFromPlatformRoleCommandHandler(
    IPlatformRoleRepository roleRepository,
    IPlatformIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<RemovePermissionFromPlatformRoleCommand>
{
    public async Task<Result> Handle(RemovePermissionFromPlatformRoleCommand request, CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var role = await roleRepository.GetByIdAsync(new PlatformRoleId(request.RoleId), cancellationToken);
        if (role is null)
            return Result.Failure(PlatformIamErrors.RoleNotFound(request.RoleId));

        try
        {
            role.RemovePermission(new PlatformPermissionId(request.PermissionId), clock.UtcNow, actorResult.Value);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(PlatformIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
