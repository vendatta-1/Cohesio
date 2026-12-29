using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Domain.Tenant.Roles;

namespace Cohesio.IAM.Application.Tenant.Roles.Create;

public sealed class CreateTenantRoleCommandHandler(
    ITenantRoleRepository roleRepository,
    ITenantIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<CreateTenantRoleCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateTenantRoleCommand request, CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireControlPlaneActor(currentActor, request.TenantId);
        if (actorResult.IsFailure)
            return Result.Failure<Guid>(actorResult.Error);

        try
        {
            var code = new TenantRoleCode(request.Code);
            if (await roleRepository.ExistsByCodeAsync(code, request.TenantId, cancellationToken))
                return Result.Failure<Guid>(TenantIamErrors.RoleCodeAlreadyExists(code.Value));

            var roleId = TenantRoleId.New();
            var role = request.TenantId.HasValue
                ? TenantRole.CreateTenantDefined(
                    roleId,
                    request.TenantId.Value,
                    code,
                    request.Name,
                    request.Description,
                    clock.UtcNow,
                    actorResult.Value)
                : TenantRole.CreateSystemDefined(
                    roleId,
                    code,
                    request.Name,
                    request.Description,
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
            return Result.Failure<Guid>(TenantIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
