using Cohesio.BuildingBlocks.Application.Abstractions.Pagination;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Domain.Platform.Roles;

namespace Cohesio.IAM.Application.Platform.Roles.List;

public sealed record ListPlatformRolesQuery(
    PaginationRequest Pagination,
    PlatformRoleStatus? Status = null) : IQuery<PagedResult<PlatformRoleDto>>, IPagedQuery;
