using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Platform.Delegations;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.RoleAssignments;
using Cohesio.IAM.Domain.Platform.Roles;
using Cohesio.IAM.Domain.Platform.Scopes;

namespace Cohesio.IAM.Domain.Tests.Platform;

public sealed class PlatformScopesAssignmentsDelegationsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly ActorReference PlatformActor = new(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform);

    [Fact]
    public void PlatformScope_enforces_scope_id_invariants_and_coverage()
    {
        var tenantId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();

        Assert.Throws<DomainRuleViolationException>(() => PlatformScope.Create(PlatformScopeType.Platform, tenantId));
        Assert.Throws<DomainRuleViolationException>(() => PlatformScope.Create(PlatformScopeType.Tenant, null));
        Assert.Throws<DomainRuleViolationException>(() => PlatformScope.Create(PlatformScopeType.Academy, Guid.Empty));

        var platformScope = PlatformScope.Platform();
        var tenantScope = PlatformScope.Tenant(tenantId);
        var otherTenantScope = PlatformScope.Tenant(otherTenantId);

        Assert.True(tenantScope.Covers(PlatformScope.Tenant(tenantId)));
        Assert.False(tenantScope.Covers(otherTenantScope));
        Assert.False(platformScope.Covers(tenantScope, allowPlatformWideInheritance: false));
        Assert.True(platformScope.Covers(tenantScope, allowPlatformWideInheritance: true));
    }

    [Fact]
    public void PlatformRoleAssignment_enforces_effective_window_and_terminal_revocation()
    {
        var assignment = PlatformRoleAssignment.Create(
            PlatformRoleAssignmentId.New(),
            PlatformOperatorId.New(),
            PlatformRoleId.New(),
            PlatformScope.Platform(),
            assignedAtUtc: Now,
            effectiveFromUtc: Now.AddHours(1),
            effectiveUntilUtc: Now.AddHours(5),
            assignedBy: PlatformActor,
            activateImmediately: false);

        Assert.Equal(PlatformRoleAssignmentStatus.Pending, assignment.Status);
        Assert.False(assignment.IsEffectiveAt(Now.AddHours(2)));

        // Cannot activate before EffectiveFromUtc
        Assert.Throws<DomainRuleViolationException>(() => assignment.Activate(Now.AddMinutes(30), PlatformActor));

        assignment.Activate(Now.AddHours(1), PlatformActor);
        Assert.True(assignment.IsEffectiveAt(Now.AddHours(2)));

        // Automatically ineffective at/after EffectiveUntilUtc without waiting for background Expire job
        Assert.False(assignment.IsEffectiveAt(Now.AddHours(5)));

        assignment.Suspend(Now.AddHours(2), PlatformActor);
        Assert.False(assignment.IsEffectiveAt(Now.AddHours(2)));

        assignment.Reactivate(Now.AddHours(3), PlatformActor);
        Assert.True(assignment.IsEffectiveAt(Now.AddHours(3)));

        assignment.Revoke(Now.AddHours(4), PlatformActor, reason: "Role no longer required");
        Assert.Equal(PlatformRoleAssignmentStatus.Revoked, assignment.Status);
        Assert.False(assignment.IsEffectiveAt(Now.AddHours(4)));

        // Revoked is terminal
        Assert.Throws<DomainRuleViolationException>(() => assignment.Reactivate(Now.AddHours(4).AddMinutes(1), PlatformActor));
        Assert.Throws<DomainRuleViolationException>(() => assignment.Revoke(Now.AddHours(4).AddMinutes(1), PlatformActor));
    }

    [Fact]
    public void PlatformAuthorizationDelegation_rejects_self_delegation_and_enforces_boundaries()
    {
        var delegatorId = PlatformOperatorId.New();
        var delegateId = PlatformOperatorId.New();
        var roleId = PlatformRoleId.New();
        var otherRoleId = PlatformRoleId.New();
        var tenantId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();

        Assert.Throws<DomainRuleViolationException>(() =>
            PlatformAuthorizationDelegation.Create(
                PlatformAuthorizationDelegationId.New(),
                delegatorId,
                delegatorId,
                roleId,
                PlatformScope.Tenant(tenantId),
                Now,
                Now,
                Now.AddDays(7),
                PlatformActor,
                activateImmediately: true));

        var delegation = PlatformAuthorizationDelegation.Create(
            PlatformAuthorizationDelegationId.New(),
            delegatorId,
            delegateId,
            roleId,
            PlatformScope.Tenant(tenantId),
            Now,
            Now,
            Now.AddDays(7),
            PlatformActor,
            activateImmediately: true);

        Assert.True(delegation.CanDelegate(roleId, PlatformScope.Tenant(tenantId), Now.AddDays(1)));
        Assert.False(delegation.CanDelegate(otherRoleId, PlatformScope.Tenant(tenantId), Now.AddDays(1)));
        Assert.False(delegation.CanDelegate(roleId, PlatformScope.Tenant(otherTenantId), Now.AddDays(1)));
        Assert.False(delegation.CanDelegate(roleId, PlatformScope.Platform(), Now.AddDays(1)));
        Assert.False(delegation.CanDelegate(roleId, PlatformScope.Tenant(tenantId), Now.AddDays(8)));

        delegation.Revoke(Now.AddDays(2), PlatformActor);
        Assert.False(delegation.CanDelegate(roleId, PlatformScope.Tenant(tenantId), Now.AddDays(2)));
    }
}
