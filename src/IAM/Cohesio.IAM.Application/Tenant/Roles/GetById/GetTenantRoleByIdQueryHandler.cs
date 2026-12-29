using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Domain.Tenant.Roles;

namespace Cohesio.IAM.Application.Tenant.Roles.GetById;

/// <summary>Handles <see cref="GetTenantRoleByIdQuery"/> by loading the role and returning its DTO.</summary>
public sealed class GetTenantRoleByIdQueryHandler(
    ITenantRoleRepository roleRepository) : IQueryHandler<GetTenantRoleByIdQuery, TenantRoleDto>
{
    /// <summary>Returns the requested Tenant role DTO or a NotFound failure result.</summary>
    public async Task<Result<TenantRoleDto>> Handle(GetTenantRoleByIdQuery request, CancellationToken cancellationToken)
    {
        if (request.RoleId == Guid.Empty)
            return Result.Failure<TenantRoleDto>(TenantIamErrors.RoleNotFound(request.RoleId));

        var role = await roleRepository.GetByIdAsync(new TenantRoleId(request.RoleId), cancellationToken);
        if (role is null)
            return Result.Failure<TenantRoleDto>(TenantIamErrors.RoleNotFound(request.RoleId));

        return Result.Success(TenantRoleDto.FromEntity(role));
    }
}
