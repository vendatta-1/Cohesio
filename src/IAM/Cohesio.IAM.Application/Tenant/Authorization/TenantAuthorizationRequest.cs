using System;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.Scopes;

namespace Cohesio.IAM.Application.Tenant.Authorization;

public sealed record TenantAuthorizationRequest(
    TenantAccountId AccountId,
    TenantMembershipId MembershipId,
    Guid TenantId,
    string PermissionCode,
    TenantScope TargetScope,
    bool AllowTenantWideInheritance = false);
