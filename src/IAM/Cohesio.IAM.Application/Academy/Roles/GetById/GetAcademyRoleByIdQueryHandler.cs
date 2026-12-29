using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Errors;
using Cohesio.IAM.Domain.Academy.Roles;

namespace Cohesio.IAM.Application.Academy.Roles.GetById;

/// <summary>Handles <see cref="GetAcademyRoleByIdQuery"/> verifying the role belongs to the requested Academy.</summary>
public sealed class GetAcademyRoleByIdQueryHandler(
    IAcademyRoleRepository roleRepository) : IQueryHandler<GetAcademyRoleByIdQuery, AcademyRoleDto>
{
    /// <summary>Returns the requested Academy role DTO or a NotFound failure result.</summary>
    public async Task<Result<AcademyRoleDto>> Handle(GetAcademyRoleByIdQuery request, CancellationToken cancellationToken)
    {
        if (request.RoleId == Guid.Empty)
            return Result.Failure<AcademyRoleDto>(AcademyIamErrors.RoleNotFound(request.RoleId));

        var role = await roleRepository.GetByIdAsync(new AcademyRoleId(request.RoleId), cancellationToken);
        if (role is null || role.AcademyId != request.AcademyId)
            return Result.Failure<AcademyRoleDto>(AcademyIamErrors.RoleNotFound(request.RoleId));

        return Result.Success(AcademyRoleDto.FromEntity(role));
    }
}
