using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy.Abstractions;

namespace Cohesio.IAM.Application.Academy.Permissions;

/// <summary>Handles <see cref="ListAcademyPermissionsQuery"/>.</summary>
public sealed class ListAcademyPermissionsQueryHandler(IAcademyPermissionRepository repository)
    : IQueryHandler<ListAcademyPermissionsQuery, IReadOnlyList<AcademyPermissionDto>>
{
    public async Task<Result<IReadOnlyList<AcademyPermissionDto>>> Handle(ListAcademyPermissionsQuery request, CancellationToken cancellationToken)
    {
        var items = await repository.ListAllAsync(cancellationToken);
        IReadOnlyList<AcademyPermissionDto> dtos = items.Select(AcademyPermissionDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
