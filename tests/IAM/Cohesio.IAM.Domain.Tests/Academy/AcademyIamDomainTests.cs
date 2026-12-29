using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Domain.Academy.Roles;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Domain.Tests.Academy;

public sealed class AcademyIamDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AcademyAccount_separates_lockout_from_suspension_and_enforces_academy_isolation()
    {
        var academyA = Guid.NewGuid();
        var academyB = Guid.NewGuid();
        var academyASystem = new ActorReference(Guid.NewGuid(), ActorType.System, IdentityContext.Academy, academyA);
        var academyBActor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyB);

        var account = AcademyAccount.Create(
            AcademyAccountId.New(),
            academyA,
            AcademyIdentityUserId.New(),
            "learner@example.com",
            "learner@example.com",
            Now,
            academyASystem);

        // Foreign Academy actor cannot activate
        Assert.Throws<DomainRuleViolationException>(() => account.Activate(Now, academyBActor));

        account.Activate(Now, academyASystem);
        Assert.True(account.IsEligibleForAuthentication);

        // Security lockout can be cleared back to Active
        account.Lock(Now.AddMinutes(1), academyASystem);
        Assert.Equal(AcademyAccountStatus.Locked, account.Status);
        account.ClearLockout(Now.AddMinutes(2), academyASystem);
        Assert.Equal(AcademyAccountStatus.Active, account.Status);

        // Administrative suspension cannot be bypassed by ClearLockout
        account.Suspend(Now.AddMinutes(3), academyASystem);
        Assert.Equal(AcademyAccountStatus.Suspended, account.Status);
        Assert.Throws<DomainRuleViolationException>(() => account.ClearLockout(Now.AddMinutes(4), academyASystem));

        account.Reactivate(Now.AddMinutes(5), academyASystem);
        Assert.True(account.IsEligibleForAuthentication);
    }

    [Fact]
    public void AcademyPermissionCode_rejects_platform_and_tenant_namespaces()
    {
        Assert.Equal("iam.accounts.read", new AcademyPermissionCode(AcademyPermissionCatalog.AccountsRead).Value);
        Assert.Equal("courses.update", new AcademyPermissionCode("courses.update").Value);

        Assert.Throws<DomainRuleViolationException>(() => new AcademyPermissionCode("platform.operators.view"));
        Assert.Throws<DomainRuleViolationException>(() => new AcademyPermissionCode("tenant.billing.read"));
    }

    [Fact]
    public void AcademyRole_protects_system_protected_roles_and_AcademyMembership_tracks_lifecycle()
    {
        var academyId = Guid.NewGuid();
        var systemActor = new ActorReference(Guid.NewGuid(), ActorType.System, IdentityContext.Academy, academyId);
        var humanActor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId);

        var ownerRole = AcademyRole.Create(
            AcademyRoleId.New(),
            academyId,
            new AcademyRoleCode("academy_owner"),
            "Academy Owner",
            "Protected ownership role",
            isSystemRole: true,
            isProtected: true,
            Now,
            systemActor);

        // Human cannot deactivate protected role
        Assert.Throws<DomainRuleViolationException>(() => ownerRole.Deactivate(Now, humanActor));

        var membership = AcademyMembership.Create(
            AcademyMembershipId.New(),
            academyId,
            AcademyAccountId.New(),
            Now,
            systemActor,
            activateImmediately: true);

        Assert.True(membership.IsEligibleForAuthorization);
        membership.Revoke(Now.AddHours(1), humanActor, "Left academy");
        Assert.False(membership.IsEligibleForAuthorization);
        Assert.Throws<DomainRuleViolationException>(() => membership.Reactivate(Now.AddHours(2), humanActor));

        var academyScope = AcademyScope.ForAcademy(academyId);
        var branchScope = AcademyScope.ForBranch(Guid.NewGuid());
        Assert.True(academyScope.Covers(branchScope, academyId, allowAcademyWideInheritance: true));
        Assert.False(academyScope.Covers(branchScope, academyId, allowAcademyWideInheritance: false));
    }
}
