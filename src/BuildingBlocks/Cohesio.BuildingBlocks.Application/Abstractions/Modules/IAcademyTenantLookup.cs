using System;
using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Modules;

/// <summary>
/// Cross-module port implemented by Tenancy allowing Academy-scoped services (such as Academy IAM)
/// to resolve the owning Tenant identifier for an Academy without coupling to Tenancy tables.
/// </summary>
public interface IAcademyTenantLookup
{
    /// <summary>Resolves the owning Tenant ID for <paramref name="academyId"/>, or <c>null</c> if not found.</summary>
    Task<Guid?> GetTenantIdForAcademyAsync(Guid academyId, CancellationToken cancellationToken = default);
}
