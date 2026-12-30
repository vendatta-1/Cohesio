using System;
using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Modules;

/// <summary>
/// Cross-module contract implemented by Subscription &amp; Billing so Tenancy can verify
/// commercial limits without coupling to Billing tables or DbContexts.
/// </summary>
public interface ITenantEntitlementChecker
{
    /// <summary>Returns whether <paramref name="tenantId"/> is permitted to create another Academy given <paramref name="currentAcademyCount"/>.</summary>
    Task<bool> CanCreateAcademyAsync(Guid tenantId, int currentAcademyCount, CancellationToken cancellationToken = default);

    /// <summary>Returns whether <paramref name="tenantId"/> is permitted to create another Branch given <paramref name="currentBranchCount"/>.</summary>
    Task<bool> CanCreateBranchAsync(Guid tenantId, int currentBranchCount, CancellationToken cancellationToken = default);

    /// <summary>Returns whether <paramref name="tenantId"/> is permitted to create another user/account given <paramref name="currentUserCount"/>.</summary>
    Task<bool> CanCreateUserAsync(Guid tenantId, int currentUserCount, CancellationToken cancellationToken = default) =>
        Task.FromResult(true);
}
