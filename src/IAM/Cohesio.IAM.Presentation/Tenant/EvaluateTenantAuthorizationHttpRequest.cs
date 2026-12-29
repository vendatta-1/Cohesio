using System;
using Cohesio.IAM.Domain.Tenant.Scopes;

namespace Cohesio.IAM.Presentation.Tenant;

/// <summary>Request payload for server-side Tenant Administration IAM authorization evaluation.</summary>
public sealed record EvaluateTenantAuthorizationHttpRequest(
    Guid AccountId,
    Guid MembershipId,
    Guid TenantId,
    string PermissionCode,
    TenantScopeType ScopeType,
    Guid ScopeId,
    bool AllowTenantWideInheritance = false);
