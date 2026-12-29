using System;
using Cohesio.BuildingBlocks.Domain.Exceptions;

namespace Cohesio.IAM.Domain.Tenant.Scopes;

/// <summary>
/// Represents an explicit authorization scope within Tenant Administration IAM.
/// </summary>
public sealed record TenantScope
{
    public TenantScopeType ScopeType { get; }
    public Guid ScopeId { get; }

    private TenantScope(TenantScopeType scopeType, Guid scopeId)
    {
        ScopeType = scopeType;
        ScopeId = scopeId;
    }

    public static TenantScope ForTenant(Guid tenantId) =>
        Create(TenantScopeType.Tenant, tenantId);

    public static TenantScope ForAcademy(Guid academyId) =>
        Create(TenantScopeType.Academy, academyId);

    public static TenantScope ForResource(Guid resourceId) =>
        Create(TenantScopeType.Resource, resourceId);

    public static TenantScope Create(TenantScopeType scopeType, Guid scopeId)
    {
        if (!Enum.IsDefined(scopeType))
            throw new DomainRuleViolationException($"Unsupported tenant scope type '{scopeType}'.");

        if (scopeId == Guid.Empty)
            throw new DomainRuleViolationException($"Tenant scope '{scopeType}' requires a non-empty ScopeId.");

        return new TenantScope(scopeType, scopeId);
    }

    public bool Covers(TenantScope targetScope, Guid owningTenantId, bool allowTenantWideInheritance = false)
    {
        ArgumentNullException.ThrowIfNull(targetScope);

        if (ScopeType == targetScope.ScopeType && ScopeId == targetScope.ScopeId)
            return true;

        if (allowTenantWideInheritance &&
            ScopeType == TenantScopeType.Tenant &&
            ScopeId == owningTenantId)
        {
            return true;
        }

        return false;
    }
}
