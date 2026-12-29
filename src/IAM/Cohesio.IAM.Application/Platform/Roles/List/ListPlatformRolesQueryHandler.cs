using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Platform.Abstractions;

namespace Cohesio.IAM.Application.Platform.Roles.List;

public sealed class ListPlatformRolesQueryHandler(
    IPlatformRoleRepository roleRepository)
    : IQueryHandler<ListPlatformRolesQuery, PagedResult<PlatformRoleDto>>
{
    public async Task<Result<PagedResult<PlatformRoleDto>>> Handle(
        ListPlatformRolesQuery request,
        CancellationToken cancellationToken)
    {
        var (items, totalCount) = await roleRepository.ListAsync(
            request.Pagination.PageNumber,
            request.Pagination.PageSize,
            request.Status,
            cancellationToken);

        var dtos = items.Select(PlatformRoleDto.FromEntity).ToList();
        return Result.Success(PagedResult<PlatformRoleDto>.Success(
            dtos,
            totalCount,
            request.Pagination.PageSize,
            request.Pagination.PageNumber));
    }
}
