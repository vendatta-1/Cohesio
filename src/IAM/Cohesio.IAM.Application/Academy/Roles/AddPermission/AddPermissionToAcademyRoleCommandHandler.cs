using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Errors;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Domain.Academy.Roles;

namespace Cohesio.IAM.Application.Academy.Roles.AddPermission;

/// <summary>Handles <see cref="AddPermissionToAcademyRoleCommand"/> verifying the permission exists in the catalog.</summary>
public sealed class AddPermissionToAcademyRoleCommandHandler(
    IAcademyRoleRepository roleRepository,
    IAcademyPermissionRepository permissionRepository,
    IAcademyIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<AddPermissionToAcademyRoleCommand>
{
    /// <summary>Attaches the registered permission to the Academy role and persists changes.</summary>
    public async Task<Result> Handle(AddPermissionToAcademyRoleCommand request, CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var role = await roleRepository.GetByIdAsync(new AcademyRoleId(request.RoleId), cancellationToken);
        if (role is null || role.AcademyId != request.AcademyId)
            return Result.Failure(AcademyIamErrors.RoleNotFound(request.RoleId));

        try
        {
            var code = new AcademyPermissionCode(request.PermissionCode);
            var permission = await permissionRepository.GetByCodeAsync(code, cancellationToken);
            if (permission is null)
                return Result.Failure(AcademyIamErrors.PermissionNotFound(code.Value));
            if (!permission.IsActive)
                return Result.Failure(AcademyIamErrors.PermissionInactive(code.Value));

            role.AddPermission(permission, clock.UtcNow, actorResult.Value);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(AcademyIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
