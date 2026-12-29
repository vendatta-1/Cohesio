using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Errors;
using Cohesio.IAM.Domain.Academy.Roles;

namespace Cohesio.IAM.Application.Academy.Roles.Create;

/// <summary>Handles <see cref="CreateAcademyRoleCommand"/> enforcing per-Academy code uniqueness and protected-role guards.</summary>
public sealed class CreateAcademyRoleCommandHandler(
    IAcademyRoleRepository roleRepository,
    IAcademyIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<CreateAcademyRoleCommand, Guid>
{
    /// <summary>Creates and persists a new Academy role inside the resolved Academy context.</summary>
    public async Task<Result<Guid>> Handle(CreateAcademyRoleCommand request, CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Result.Failure<Guid>(actorResult.Error);

        try
        {
            var code = new AcademyRoleCode(request.Code);
            if (await roleRepository.ExistsByCodeAsync(code, cancellationToken))
                return Result.Failure<Guid>(AcademyIamErrors.RoleCodeAlreadyExists(code.Value));

            var roleId = AcademyRoleId.New();
            var role = AcademyRole.Create(
                roleId,
                request.AcademyId,
                code,
                request.Name,
                request.Description,
                request.IsSystemRole,
                request.IsProtected,
                clock.UtcNow,
                actorResult.Value);

            await roleRepository.AddAsync(role, cancellationToken);
            var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
            if (saveResult.IsFailure)
                return Result.Failure<Guid>(saveResult.Error);

            return Result.Success(roleId.Value);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure<Guid>(AcademyIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
