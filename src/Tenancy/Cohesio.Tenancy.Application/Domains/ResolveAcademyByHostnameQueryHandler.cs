using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Tenancy.Application.Abstractions;
using Cohesio.Tenancy.Application.Errors;
using Cohesio.Tenancy.Domain;

namespace Cohesio.Tenancy.Application.Domains;

/// <summary>Handles <see cref="ResolveAcademyByHostnameQuery"/>.</summary>
public sealed class ResolveAcademyByHostnameQueryHandler(ITenancyRepository repository)
    : IQueryHandler<ResolveAcademyByHostnameQuery, ResolvedAcademyDto>
{
    public async Task<Result<ResolvedAcademyDto>> Handle(ResolveAcademyByHostnameQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Hostname))
            return Result.Failure<ResolvedAcademyDto>(TenancyErrors.DomainRuleViolation("Hostname is required."));

        var normalized = request.Hostname.Trim().ToLowerInvariant();
        var domain = await repository.GetVerifiedDomainByHostnameAsync(normalized, cancellationToken);
        if (domain is null)
            return Result.Failure<ResolvedAcademyDto>(TenancyErrors.DomainNotFound(normalized));

        var academy = await repository.GetAcademyByIdAsync(domain.AcademyId, cancellationToken);
        if (academy is null || academy.Status != AcademyStatus.Active)
            return Result.Failure<ResolvedAcademyDto>(TenancyErrors.DomainNotFound(normalized));

        return Result.Success(new ResolvedAcademyDto(academy.Id, academy.TenantId, academy.Name, academy.DisplayName, domain.Hostname));
    }
}
