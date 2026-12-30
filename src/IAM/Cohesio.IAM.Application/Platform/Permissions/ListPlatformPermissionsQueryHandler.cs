using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Platform.Abstractions;

namespace Cohesio.IAM.Application.Platform.Permissions;

/// <summary>Handles <see cref="ListPlatformPermissionsQuery"/>.</summary>
public sealed class ListPlatformPermissionsQueryHandler(IPlatformPermissionRepository repository)
    : IQueryHandler<ListPlatformPermissionsQuery, IReadOnlyList<PlatformPermissionDto>>
{
    public async Task<Result<IReadOnlyList<PlatformPermissionDto>>> Handle(ListPlatformPermissionsQuery request, CancellationToken cancellationToken)
    {
        var items = await repository.ListAllAsync(cancellationToken);
        IReadOnlyList<PlatformPermissionDto> dtos = items.Select(PlatformPermissionDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
