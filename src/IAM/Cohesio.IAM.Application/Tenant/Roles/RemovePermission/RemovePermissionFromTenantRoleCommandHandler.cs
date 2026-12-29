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

namespace Cohesio.IAM.Application.Tenant.Roles.RemovePermission;

/// <summary>
/// Handles <see cref="RemovePermissionFromTenantRoleCommand"/> by detaching the permission and incrementing role version.
/// </summary>
public sealed class RemovePermissionFromTenantRoleCommandHandler(
    ITenantRoleRepository roleRepository,
    ITenantIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<RemovePermissionFromTenantRoleCommand>
{
    /// <summary>Removes the specified permission from the Tenant role and commits via unit of work.</summary>
    public async Task<Result> Handle(RemovePermissionFromTenantRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await roleRepository.GetByIdAsync(new TenantRoleId(request.RoleId), cancellationToken);
        if (role is null)
            return Result.Failure(TenantIamErrors.RoleNotFound(request.RoleId));

        var actorResult = TenantActorGuard.RequireControlPlaneActor(currentActor, role.TenantId);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        try
        {
            role.RemovePermission(new TenantPermissionId(request.PermissionId), clock.UtcNow, actorResult.Value);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(TenantIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
