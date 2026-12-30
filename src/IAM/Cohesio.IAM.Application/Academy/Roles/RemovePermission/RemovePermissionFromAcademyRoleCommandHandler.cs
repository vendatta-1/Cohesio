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

namespace Cohesio.IAM.Application.Academy.Roles.RemovePermission;

/// <summary>Handles <see cref="RemovePermissionFromAcademyRoleCommand"/>.</summary>
public sealed class RemovePermissionFromAcademyRoleCommandHandler(
    IAcademyRoleRepository roleRepository,
    IAcademyIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<RemovePermissionFromAcademyRoleCommand>
{
    public async Task<Result> Handle(RemovePermissionFromAcademyRoleCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure(AcademyIamErrors.ActorRequired());

        var role = await roleRepository.GetByIdAsync(new AcademyRoleId(request.RoleId), cancellationToken);
        if (role is null || role.AcademyId != request.AcademyId)
            return Result.Failure(AcademyIamErrors.RoleNotFound(request.RoleId));

        try
        {
            role.RemovePermission(new AcademyPermissionId(request.PermissionId), clock.UtcNow, currentActor.Actor);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(AcademyIamErrors.DomainRuleViolation(ex.Message));
        }

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
