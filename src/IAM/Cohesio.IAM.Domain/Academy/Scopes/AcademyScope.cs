using System;
using Cohesio.BuildingBlocks.Domain.Exceptions;

namespace Cohesio.IAM.Domain.Academy.Scopes;

/// <summary>
/// Represents an explicit authorization scope inside one Academy (Academy, Branch, or Resource).
/// </summary>
public sealed record AcademyScope
{
    public AcademyScopeType ScopeType { get; }
    public Guid ScopeId { get; }

    private AcademyScope(AcademyScopeType scopeType, Guid scopeId)
    {
        ScopeType = scopeType;
        ScopeId = scopeId;
    }

    public static AcademyScope ForAcademy(Guid academyId) =>
        Create(AcademyScopeType.Academy, academyId);

    public static AcademyScope ForBranch(Guid branchId) =>
        Create(AcademyScopeType.Branch, branchId);

    public static AcademyScope ForResource(Guid resourceId) =>
        Create(AcademyScopeType.Resource, resourceId);

    public static AcademyScope Create(AcademyScopeType scopeType, Guid scopeId)
    {
        if (!Enum.IsDefined(scopeType))
            throw new DomainRuleViolationException($"Unsupported Academy scope type '{scopeType}'.");

        if (scopeId == Guid.Empty)
            throw new DomainRuleViolationException($"Academy scope '{scopeType}' requires a non-empty ScopeId.");

        return new AcademyScope(scopeType, scopeId);
    }

    public bool Covers(AcademyScope targetScope, Guid owningAcademyId, bool allowAcademyWideInheritance = false)
    {
        ArgumentNullException.ThrowIfNull(targetScope);

        if (ScopeType == targetScope.ScopeType && ScopeId == targetScope.ScopeId)
            return true;

        if (allowAcademyWideInheritance &&
            ScopeType == AcademyScopeType.Academy &&
            ScopeId == owningAcademyId)
        {
            return true;
        }

        return false;
    }
}
