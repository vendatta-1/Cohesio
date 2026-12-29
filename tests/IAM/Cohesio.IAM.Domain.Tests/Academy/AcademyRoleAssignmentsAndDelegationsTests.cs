using System;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Delegations;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.RoleAssignments;
using Cohesio.IAM.Domain.Academy.Roles;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Domain.Tests.Academy;

/// <summary>
/// Unit tests verifying Academy role assignment and delegation lifecycles across Academy and Branch scopes.
/// </summary>
public sealed class AcademyRoleAssignmentsAndDelegationsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AcademyRoleAssignment_enforces_academy_scope_window_and_terminal_revocation()
    {
        var academyA = Guid.NewGuid();
        var academyB = Guid.NewGuid();
        var branch1 = Guid.NewGuid();
        var actorA = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyA);

        // Academy-scoped assignment cannot target another Academy
        Assert.Throws<DomainRuleViolationException>(() =>
            AcademyRoleAssignment.Create(
                AcademyRoleAssignmentId.New(),
                academyA,
                AcademyMembershipId.New(),
                AcademyRoleId.New(),
                AcademyScope.ForAcademy(academyB),
                Now,
                Now,
                Now.AddDays(5),
                actorA,
                activateImmediately: true));

        var branchAssignment = AcademyRoleAssignment.Create(
            AcademyRoleAssignmentId.New(),
            academyA,
            AcademyMembershipId.New(),
            AcademyRoleId.New(),
            AcademyScope.ForBranch(branch1),
            Now,
            Now,
            Now.AddHours(3),
            actorA,
            activateImmediately: true);

        Assert.True(branchAssignment.IsEffectiveAt(Now.AddHours(1)));
        Assert.False(branchAssignment.IsEffectiveAt(Now.AddHours(3)));

        branchAssignment.Revoke(Now.AddHours(1), actorA, "Branch role ended");
        Assert.False(branchAssignment.IsEffectiveAt(Now.AddHours(1)));
        Assert.Throws<DomainRuleViolationException>(() => branchAssignment.Reactivate(Now.AddHours(2), actorA));
    }

    [Fact]
    public void AcademyAuthorizationDelegation_enforces_branch_boundary_and_blocks_self_delegation()
    {
        var academyId = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var branchB = Guid.NewGuid();
        var roleId = AcademyRoleId.New();
        var actor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId);
        var delegator = AcademyMembershipId.New();
        var delegateMem = AcademyMembershipId.New();

        Assert.Throws<DomainRuleViolationException>(() =>
            AcademyAuthorizationDelegation.Create(
                AcademyAuthorizationDelegationId.New(),
                academyId,
                delegator,
                delegator,
                roleId,
                AcademyScope.ForBranch(branchA),
                Now,
                Now,
                Now.AddDays(7),
                actor,
                activateImmediately: true));

        var branchDelegation = AcademyAuthorizationDelegation.Create(
            AcademyAuthorizationDelegationId.New(),
            academyId,
            delegator,
            delegateMem,
            roleId,
            AcademyScope.ForBranch(branchA),
            Now,
            Now,
            Now.AddDays(7),
            actor,
            activateImmediately: true);

        Assert.True(branchDelegation.CanDelegate(roleId, AcademyScope.ForBranch(branchA), Now.AddDays(1)));
        Assert.False(branchDelegation.CanDelegate(roleId, AcademyScope.ForBranch(branchB), Now.AddDays(1)));
        Assert.False(branchDelegation.CanDelegate(roleId, AcademyScope.ForAcademy(academyId), Now.AddDays(1)));
    }
}
