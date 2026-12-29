using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Platform.Abstractions;

namespace Cohesio.IAM.Application.Platform.Operators.List;

public sealed class ListPlatformOperatorsQueryHandler(
    IPlatformOperatorRepository operatorRepository)
    : IQueryHandler<ListPlatformOperatorsQuery, PagedResult<PlatformOperatorDto>>
{
    public async Task<Result<PagedResult<PlatformOperatorDto>>> Handle(
        ListPlatformOperatorsQuery request,
        CancellationToken cancellationToken)
    {
        var (items, totalCount) = await operatorRepository.ListAsync(
            request.Pagination.PageNumber,
            request.Pagination.PageSize,
            request.Status,
            cancellationToken);

        var dtos = items.Select(PlatformOperatorDto.FromEntity).ToList();
        return Result.Success(PagedResult<PlatformOperatorDto>.Success(
            dtos,
            totalCount,
            request.Pagination.PageSize,
            request.Pagination.PageNumber));
    }
}
