using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Domain.Tenant.Roles;

namespace Cohesio.IAM.Application.Tenant.Roles.AddPermission;

/// <summary>
/// Handles <see cref="AddPermissionToTenantRoleCommand"/> by validating the catalog permission and attaching it to the role.
/// </summary>
public sealed class AddPermissionToTenantRoleCommandHandler(
    ITenantRoleRepository roleRepository,
    ITenantPermissionRepository permissionRepository,
    ITenantIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<AddPermissionToTenantRoleCommand>
{
    /// <summary>Adds the validated Tenant permission to the target role and persists changes.</summary>
    public async Task<Result> Handle(AddPermissionToTenantRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await roleRepository.GetByIdAsync(new TenantRoleId(request.RoleId), cancellationToken);
        if (role is null)
            return Result.Failure(TenantIamErrors.RoleNotFound(request.RoleId));

        var actorResult = TenantActorGuard.RequireControlPlaneActor(currentActor, role.TenantId);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        try
        {
            var code = new TenantPermissionCode(request.PermissionCode);
            var permission = await permissionRepository.GetByCodeAsync(code, cancellationToken);
            if (permission is null)
                return Result.Failure(TenantIamErrors.PermissionNotFound(code.Value));
            if (!permission.IsActive)
                return Result.Failure(TenantIamErrors.PermissionInactive(code.Value));

            role.AddPermission(permission, clock.UtcNow, actorResult.Value);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(TenantIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
