using System;
using System.Collections.Generic;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Modules;

/// <summary>
/// Cross-module snapshot of a Tenant's current resource consumption across Tenancy and IAM
/// used by Billing quota dashboards and seat counters.
/// </summary>
public sealed record TenantResourceUsage(
    int AcademiesCount,
    int TotalBranchesCount,
    IReadOnlyDictionary<Guid, int> BranchesPerAcademy,
    int TenantAccountsCount,
    int AcademyAccountsCount)
{
    /// <summary>Total active/non-deactivated accounts managed under the Tenant across Tenant IAM and Academy IAM.</summary>
    public int TotalAccountsCount => TenantAccountsCount + AcademyAccountsCount;
}
