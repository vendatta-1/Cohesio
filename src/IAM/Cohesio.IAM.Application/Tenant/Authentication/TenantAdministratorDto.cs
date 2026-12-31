using System;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Memberships;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Safe projection describing a Tenant Administrator holding the system-defined <c>tenant_admin</c> role.
/// </summary>
public sealed record TenantAdministratorDto(
    Guid AccountId,
    Guid TenantId,
    string Email,
    string? DisplayName,
    bool EmailConfirmed,
    TenantAccountStatus AccountStatus,
    TenantMembershipStatus? MembershipStatus,
    string RoleCode,
    string RoleName,
    DateTimeOffset AssignedAtUtc);
