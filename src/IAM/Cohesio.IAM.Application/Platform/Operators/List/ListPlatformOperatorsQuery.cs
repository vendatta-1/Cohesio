using Cohesio.BuildingBlocks.Application.Abstractions.Pagination;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Domain.Platform.Operators;

namespace Cohesio.IAM.Application.Platform.Operators.List;

public sealed record ListPlatformOperatorsQuery(
    PaginationRequest Pagination,
    PlatformOperatorStatus? Status = null) : IQuery<PagedResult<PlatformOperatorDto>>, IPagedQuery;
