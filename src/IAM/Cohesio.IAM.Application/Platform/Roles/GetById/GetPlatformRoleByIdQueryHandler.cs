using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Errors;
using Cohesio.IAM.Domain.Platform.Roles;

namespace Cohesio.IAM.Application.Platform.Roles.GetById;

public sealed class GetPlatformRoleByIdQueryHandler(
    IPlatformRoleRepository roleRepository) : IQueryHandler<GetPlatformRoleByIdQuery, PlatformRoleDto>
{
    public async Task<Result<PlatformRoleDto>> Handle(GetPlatformRoleByIdQuery request, CancellationToken cancellationToken)
    {
        if (request.RoleId == Guid.Empty)
            return Result.Failure<PlatformRoleDto>(PlatformIamErrors.RoleNotFound(request.RoleId));

        var role = await roleRepository.GetByIdAsync(new PlatformRoleId(request.RoleId), cancellationToken);
        if (role is null)
            return Result.Failure<PlatformRoleDto>(PlatformIamErrors.RoleNotFound(request.RoleId));

        return Result.Success(PlatformRoleDto.FromEntity(role));
    }
}
