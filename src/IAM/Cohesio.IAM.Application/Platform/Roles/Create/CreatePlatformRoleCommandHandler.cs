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
using Cohesio.IAM.Domain.Platform.Roles;

namespace Cohesio.IAM.Application.Platform.Roles.Create;

public sealed class CreatePlatformRoleCommandHandler(
    IPlatformRoleRepository roleRepository,
    IPlatformIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<CreatePlatformRoleCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreatePlatformRoleCommand request, CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Result.Failure<Guid>(actorResult.Error);

        try
        {
            var code = new PlatformRoleCode(request.Code);
            if (await roleRepository.ExistsByCodeAsync(code, cancellationToken))
                return Result.Failure<Guid>(PlatformIamErrors.RoleCodeAlreadyExists(code.Value));

            var roleId = PlatformRoleId.New();
            var role = PlatformRole.Create(
                roleId,
                code,
                request.Name,
                request.Description,
                request.IsSystemDefined,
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
            return Result.Failure<Guid>(PlatformIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
