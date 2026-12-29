using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Domain.Tenant.Memberships;

namespace Cohesio.IAM.Application.Tenant.Memberships.GetById;

/// <summary>
/// Handles <see cref="GetTenantMembershipByIdQuery"/> by loading the Tenant membership and mapping it to a DTO.
/// </summary>
public sealed class GetTenantMembershipByIdQueryHandler(
    ITenantMembershipRepository membershipRepository) : IQueryHandler<GetTenantMembershipByIdQuery, TenantMembershipDto>
{
    /// <summary>Returns the Tenant membership DTO or a NotFound failure result.</summary>
    public async Task<Result<TenantMembershipDto>> Handle(GetTenantMembershipByIdQuery request, CancellationToken cancellationToken)
    {
        if (request.MembershipId == Guid.Empty)
            return Result.Failure<TenantMembershipDto>(TenantIamErrors.MembershipNotFound(request.MembershipId));

        var membership = await membershipRepository.GetByIdAsync(new TenantMembershipId(request.MembershipId), cancellationToken);
        if (membership is null)
            return Result.Failure<TenantMembershipDto>(TenantIamErrors.MembershipNotFound(request.MembershipId));

        return Result.Success(TenantMembershipDto.FromEntity(membership));
    }
}
