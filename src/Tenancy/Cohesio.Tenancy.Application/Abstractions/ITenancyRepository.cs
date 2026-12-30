using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Tenancy.Domain;

namespace Cohesio.Tenancy.Application.Abstractions;

/// <summary>Persistence repository contract for the Tenancy bounded context.</summary>
public interface ITenancyRepository
{
    Task<bool> TenantNameExistsAsync(string normalizedName, CancellationToken ct = default);
    Task<Tenant?> GetTenantByIdAsync(Guid tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<Tenant>> ListTenantsAsync(CancellationToken ct = default);
    Task AddTenantAsync(Tenant tenant, CancellationToken ct = default);

    Task<Academy?> GetAcademyByIdAsync(Guid academyId, CancellationToken ct = default);
    Task<IReadOnlyList<Academy>> ListAcademiesAsync(Guid? tenantId, CancellationToken ct = default);
    Task<int> CountNonArchivedAcademiesAsync(Guid tenantId, CancellationToken ct = default);
    Task AddAcademyAsync(Academy academy, CancellationToken ct = default);
    Task AddDatabaseRegistrationAsync(AcademyDatabaseRegistration registration, CancellationToken ct = default);

    Task<IReadOnlyList<Branch>> ListBranchesAsync(Guid academyId, CancellationToken ct = default);
    Task<int> CountNonArchivedBranchesAsync(Guid academyId, CancellationToken ct = default);
    Task AddBranchAsync(Branch branch, CancellationToken ct = default);

    Task<bool> HostnameExistsAsync(string normalizedHostname, CancellationToken ct = default);
    Task<AcademyDomain?> GetVerifiedDomainByHostnameAsync(string normalizedHostname, CancellationToken ct = default);
    Task<IReadOnlyList<AcademyDomain>> GetPrimaryDomainsAsync(Guid academyId, CancellationToken ct = default);
    Task AddDomainAsync(AcademyDomain domain, CancellationToken ct = default);
}
