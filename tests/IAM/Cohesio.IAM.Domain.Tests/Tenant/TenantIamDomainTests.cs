using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Delegations;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Domain.Tenant.RoleAssignments;
using Cohesio.IAM.Domain.Tenant.Roles;
using Cohesio.IAM.Domain.Tenant.Scopes;

namespace Cohesio.IAM.Domain.Tests.Tenant;

public sealed class TenantIamDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
    private static readonly ActorReference PlatformSystem = new(Guid.NewGuid(), ActorType.System, IdentityContext.Platform);

    [Fact]
    public void TenantAccount_and_independent_multi_tenant_memberships_preserve_isolation()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var tenantAActor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Tenant, tenantA);
        var academyActor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, Guid.NewGuid());

        // Academy actors cannot create Tenant accounts
        Assert.Throws<DomainRuleViolationException>(() =>
            TenantAccount.Create(
                TenantAccountId.New(),
                TenantIdentityUserId.New(),
                "Admin",
                "admin@tenant.test",
                Now,
                academyActor));

        var account = TenantAccount.Create(
            TenantAccountId.New(),
            TenantIdentityUserId.New(),
            "Tenant Admin",
            "Admin@Tenant.Test",
            Now,
            PlatformSystem);

        Assert.Equal("admin@tenant.test", account.ContactEmail);
        account.Activate(Now, PlatformSystem);
        Assert.True(account.IsEligibleForAuthentication);

        var membershipA = TenantMembership.Create(TenantMembershipId.New(), account.Id, tenantA, Now, tenantAActor, activateImmediately: true);
        var membershipB = TenantMembership.Create(TenantMembershipId.New(), account.Id, tenantB, Now, PlatformSystem, activateImmediately: true);

        // Tenant A actor cannot suspend Tenant B membership
        Assert.Throws<DomainRuleViolationException>(() => membershipB.Suspend(Now.AddMinutes(1), tenantAActor));

        // Suspending membership in Tenant A leaves Tenant B membership Active
        membershipA.Suspend(Now.AddMinutes(1), tenantAActor);
        Assert.False(membershipA.IsEligibleForAuthorization);
        Assert.True(membershipB.IsEligibleForAuthorization);
    }

    [Fact]
    public void TenantRole_enforces_system_vs_tenant_defined_ownership_rules()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var tenantAActor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Tenant, tenantA);

        var perm = TenantPermission.Create(
            TenantPermissionId.New(),
            new TenantPermissionCode(TenantPermissionCatalog.AcademiesRead),
            "Read Academies",
            "View Tenant academies",
            "academies",
            Now,
            PlatformSystem);

        var systemRole = TenantRole.CreateSystemDefined(
            TenantRoleId.New(),
            new TenantRoleCode("tenant_owner"),
            "Tenant Owner",
            "System owner role",
            Now,
            PlatformSystem);

        Assert.True(systemRole.IsAssignableToTenant(tenantA));
        Assert.True(systemRole.IsAssignableToTenant(tenantB));

        // Ordinary Tenant actor cannot mutate a SystemDefined role
        Assert.Throws<DomainRuleViolationException>(() => systemRole.AddPermission(perm, Now, tenantAActor));
        Assert.Throws<DomainRuleViolationException>(() => systemRole.Deactivate(Now, tenantAActor));

        // Tenant-defined role is assignable only to its owning Tenant
        var customRole = TenantRole.CreateTenantDefined(
            TenantRoleId.New(),
            tenantA,
            new TenantRoleCode("finance_viewer"),
            "Finance Viewer",
            "Custom tenant role",
            Now,
            tenantAActor);

        Assert.True(customRole.IsAssignableToTenant(tenantA));
        Assert.False(customRole.IsAssignableToTenant(tenantB));
    }

    [Fact]
    public void TenantRoleAssignment_and_Delegation_enforce_tenant_boundaries_and_expiration()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var academyA = Guid.NewGuid();
        var actorA = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Tenant, tenantA);

        // Tenant-scoped assignment cannot target another Tenant
        Assert.Throws<DomainRuleViolationException>(() =>
            TenantRoleAssignment.Create(
                TenantRoleAssignmentId.New(),
                tenantA,
                TenantMembershipId.New(),
                TenantRoleId.New(),
                TenantScope.ForTenant(tenantB),
                Now,
                Now,
                Now.AddHours(2),
                actorA,
                activateImmediately: true));

        var delegation = TenantAuthorizationDelegation.Create(
            TenantAuthorizationDelegationId.New(),
            tenantA,
            TenantMembershipId.New(),
            TenantMembershipId.New(),
            TenantRoleId.New(),
            TenantScope.ForTenant(tenantA),
            Now,
            Now,
            Now.AddDays(1),
            actorA,
            activateImmediately: true);

        Assert.True(delegation.CanDelegate(delegation.AllowedRoleId, TenantScope.ForAcademy(academyA), Now.AddHours(1)));
        Assert.False(delegation.CanDelegate(delegation.AllowedRoleId, TenantScope.ForAcademy(academyA), Now.AddDays(1)));
    }
}
