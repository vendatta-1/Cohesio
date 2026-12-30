using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy.Abstractions;

namespace Cohesio.IAM.Application.Academy.Roles.List;

/// <summary>Handles <see cref="ListAcademyRolesQuery"/>.</summary>
public sealed class ListAcademyRolesQueryHandler(IAcademyRoleRepository repository)
    : IQueryHandler<ListAcademyRolesQuery, IReadOnlyList<AcademyRoleDto>>
{
    public async Task<Result<IReadOnlyList<AcademyRoleDto>>> Handle(ListAcademyRolesQuery request, CancellationToken cancellationToken)
    {
        var items = await repository.ListByAcademyAsync(request.AcademyId, cancellationToken);
        IReadOnlyList<AcademyRoleDto> dtos = items.Select(AcademyRoleDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
