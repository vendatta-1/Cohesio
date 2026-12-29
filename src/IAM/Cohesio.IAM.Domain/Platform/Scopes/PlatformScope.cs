using System;
using Cohesio.BuildingBlocks.Domain.Exceptions;

namespace Cohesio.IAM.Domain.Platform.Scopes;

/// <summary>
/// Represents an explicit authorization scope within Platform IAM.
/// </summary>
public sealed record PlatformScope
{
    public PlatformScopeType ScopeType { get; }
    public Guid? ScopeId { get; }

    private PlatformScope(PlatformScopeType scopeType, Guid? scopeId)
    {
        ScopeType = scopeType;
        ScopeId = scopeId;
    }

    public static PlatformScope Platform() => new(PlatformScopeType.Platform, null);

    public static PlatformScope Tenant(Guid tenantId) =>
        Create(PlatformScopeType.Tenant, tenantId);

    public static PlatformScope Academy(Guid academyId) =>
        Create(PlatformScopeType.Academy, academyId);

    public static PlatformScope Resource(Guid resourceId) =>
        Create(PlatformScopeType.Resource, resourceId);

    public static PlatformScope Create(PlatformScopeType scopeType, Guid? scopeId)
    {
        if (!Enum.IsDefined(scopeType))
            throw new DomainRuleViolationException($"Unsupported platform scope type '{scopeType}'.");

        if (scopeType == PlatformScopeType.Platform)
        {
            if (scopeId.HasValue)
                throw new DomainRuleViolationException("Platform scope must not specify a ScopeId.");

            return new PlatformScope(PlatformScopeType.Platform, null);
        }

        if (!scopeId.HasValue || scopeId.Value == Guid.Empty)
            throw new DomainRuleViolationException($"Scope type '{scopeType}' requires a non-empty ScopeId.");

        return new PlatformScope(scopeType, scopeId.Value);
    }

    public bool Covers(PlatformScope targetScope, bool allowPlatformWideInheritance = false)
    {
        ArgumentNullException.ThrowIfNull(targetScope);

        if (ScopeType == targetScope.ScopeType && ScopeId == targetScope.ScopeId)
            return true;

        if (allowPlatformWideInheritance && ScopeType == PlatformScopeType.Platform)
            return true;

        return false;
    }
}
