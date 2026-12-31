using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Tenancy.Application.Abstractions;
using Cohesio.Tenancy.Application.Errors;
using Cohesio.Tenancy.Domain;

namespace Cohesio.Tenancy.Application.Domains;

/// <summary>
/// Handles <see cref="GetPublicAcademyProfileQuery"/> by returning safe display metadata
/// for active Academies only.
/// </summary>
public sealed class GetPublicAcademyProfileQueryHandler(ITenancyRepository repository)
    : IQueryHandler<GetPublicAcademyProfileQuery, PublicAcademyProfileDto>
{
    /// <inheritdoc />
    public async Task<Result<PublicAcademyProfileDto>> Handle(
        GetPublicAcademyProfileQuery request,
        CancellationToken cancellationToken)
    {
        var academy = await repository.GetAcademyByIdAsync(request.AcademyId, cancellationToken);
        if (academy is null || academy.Status != AcademyStatus.Active)
            return Result.Failure<PublicAcademyProfileDto>(TenancyErrors.AcademyNotFound(request.AcademyId));

        var domains = await repository.GetPrimaryDomainsAsync(academy.Id, cancellationToken);
        return Result.Success(new PublicAcademyProfileDto(
            academy.Id,
            academy.Name,
            academy.DisplayName,
            domains.FirstOrDefault()?.Hostname));
    }
}
