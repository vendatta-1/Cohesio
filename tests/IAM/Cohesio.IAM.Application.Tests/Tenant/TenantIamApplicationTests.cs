using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Authorization;
using Cohesio.IAM.Application.Tenant.Delegations;
using Cohesio.IAM.Application.Tenant.Delegations.Create;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Application.Tenant.RoleAssignments;
using Cohesio.IAM.Application.Tenant.RoleAssignments.Assign;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Delegations;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Domain.Tenant.RoleAssignments;
using Cohesio.IAM.Domain.Tenant.Roles;
using Cohesio.IAM.Domain.Tenant.Scopes;

namespace Cohesio.IAM.Application.Tests.Tenant;

public sealed class TenantIamApplicationTests
{
    private sealed class FakeClock(DateTimeOffset initialUtc) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = initialUtc;
    }

    private sealed class FakeCurrentActor(ActorReference? actor) : ICurrentActor
    {
        public ActorReference? Actor { get; set; } = actor;
    }

    private sealed class FakeUnitOfWork : ITenantIamUnitOfWork
    {
        public Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Success());
    }

    private sealed class InMemoryTenantIamStore :
        ITenantAccountRepository,
        ITenantMembershipRepository,
        ITenantPermissionRepository,
        ITenantRoleRepository,
        ITenantRoleAssignmentRepository,
        ITenantAuthorizationDelegationRepository
    {
        public List<TenantAccount> Accounts { get; } = [];
        public List<TenantMembership> Memberships { get; } = [];
        public List<TenantPermission> Permissions { get; } = [];
        public List<TenantRole> Roles { get; } = [];
        public List<TenantRoleAssignment> Assignments { get; } = [];
        public List<TenantAuthorizationDelegation> Delegations { get; } = [];

        Task<TenantAccount?> ITenantAccountRepository.GetByIdAsync(TenantAccountId id, CancellationToken _) =>
            Task.FromResult(Accounts.SingleOrDefault(x => x.Id == id));

        Task<TenantAccount?> ITenantAccountRepository.GetByIdentityUserIdAsync(TenantIdentityUserId id, CancellationToken _) =>
            Task.FromResult(Accounts.SingleOrDefault(x => x.IdentityUserId == id));

        Task<bool> ITenantAccountRepository.ExistsByIdentityUserIdAsync(TenantIdentityUserId id, CancellationToken _) =>
            Task.FromResult(Accounts.Any(x => x.IdentityUserId == id));

        Task ITenantAccountRepository.AddAsync(TenantAccount account, CancellationToken _)
        {
            Accounts.Add(account);
            return Task.CompletedTask;
        }

        Task<TenantMembership?> ITenantMembershipRepository.GetByIdAsync(TenantMembershipId id, CancellationToken _) =>
            Task.FromResult(Memberships.SingleOrDefault(x => x.Id == id));

        Task<TenantMembership?> ITenantMembershipRepository.GetActiveOrPendingAsync(TenantAccountId accountId, Guid tenantId, CancellationToken _) =>
            Task.FromResult(Memberships.SingleOrDefault(x =>
                x.TenantAccountId == accountId &&
                x.TenantId == tenantId &&
                (x.Status == TenantMembershipStatus.Active || x.Status == TenantMembershipStatus.Pending)));

        Task<IReadOnlyList<TenantMembership>> ITenantMembershipRepository.GetByAccountIdAsync(TenantAccountId accountId, CancellationToken _) =>
            Task.FromResult<IReadOnlyList<TenantMembership>>(Memberships.Where(x => x.TenantAccountId == accountId).ToList());

        Task ITenantMembershipRepository.AddAsync(TenantMembership membership, CancellationToken _)
        {
            Memberships.Add(membership);
            return Task.CompletedTask;
        }

        Task<TenantPermission?> ITenantPermissionRepository.GetByIdAsync(TenantPermissionId id, CancellationToken _) =>
            Task.FromResult(Permissions.SingleOrDefault(x => x.Id == id));

        Task<TenantPermission?> ITenantPermissionRepository.GetByCodeAsync(TenantPermissionCode code, CancellationToken _) =>
            Task.FromResult(Permissions.SingleOrDefault(x => x.Code == code));

        Task ITenantPermissionRepository.AddAsync(TenantPermission permission, CancellationToken _)
        {
            Permissions.Add(permission);
            return Task.CompletedTask;
        }

        Task<TenantRole?> ITenantRoleRepository.GetByIdAsync(TenantRoleId id, CancellationToken _) =>
            Task.FromResult(Roles.SingleOrDefault(x => x.Id == id));

        Task<bool> ITenantRoleRepository.ExistsByCodeAsync(TenantRoleCode code, Guid? tenantId, CancellationToken _) =>
            Task.FromResult(Roles.Any(x => x.Code == code && x.TenantId == tenantId));

        Task<IReadOnlyList<TenantRole>> ITenantRoleRepository.GetByIdsAsync(IReadOnlyCollection<TenantRoleId> ids, CancellationToken _) =>
            Task.FromResult<IReadOnlyList<TenantRole>>(Roles.Where(x => ids.Contains(x.Id)).ToList());

        Task ITenantRoleRepository.AddAsync(TenantRole role, CancellationToken _)
        {
            Roles.Add(role);
            return Task.CompletedTask;
        }

        Task<TenantRoleAssignment?> ITenantRoleAssignmentRepository.GetByIdAsync(TenantRoleAssignmentId id, CancellationToken _) =>
            Task.FromResult(Assignments.SingleOrDefault(x => x.Id == id));

        Task<IReadOnlyList<TenantRoleAssignment>> ITenantRoleAssignmentRepository.GetByMembershipIdAsync(TenantMembershipId id, CancellationToken _) =>
            Task.FromResult<IReadOnlyList<TenantRoleAssignment>>(Assignments.Where(x => x.MembershipId == id).ToList());

        Task ITenantRoleAssignmentRepository.AddAsync(TenantRoleAssignment assignment, CancellationToken _)
        {
            Assignments.Add(assignment);
            return Task.CompletedTask;
        }

        Task<TenantAuthorizationDelegation?> ITenantAuthorizationDelegationRepository.GetByIdAsync(TenantAuthorizationDelegationId id, CancellationToken _) =>
            Task.FromResult(Delegations.SingleOrDefault(x => x.Id == id));

        Task<IReadOnlyList<TenantAuthorizationDelegation>> ITenantAuthorizationDelegationRepository.GetByDelegateMembershipIdAsync(TenantMembershipId id, CancellationToken _) =>
            Task.FromResult<IReadOnlyList<TenantAuthorizationDelegation>>(Delegations.Where(x => x.DelegateMembershipId == id).ToList());

        Task ITenantAuthorizationDelegationRepository.AddAsync(TenantAuthorizationDelegation delegation, CancellationToken _)
        {
            Delegations.Add(delegation);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task AssignTenantRole_rejects_foreign_tenant_role_and_enforces_delegation()
    {
        var now = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var academyA = Guid.NewGuid();
        var platformSystem = new ActorReference(Guid.NewGuid(), ActorType.System, IdentityContext.Platform);
        var tenantAHuman = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Tenant, tenantA);

        var clock = new FakeClock(now);
        var currentActor = new FakeCurrentActor(tenantAHuman);
        var store = new InMemoryTenantIamStore();
        var uow = new FakeUnitOfWork();

        var ownerAcc = TenantAccount.Create(TenantAccountId.New(), TenantIdentityUserId.New(), "Owner", "o@a.test", now, platformSystem);
        var adminAcc = TenantAccount.Create(TenantAccountId.New(), TenantIdentityUserId.New(), "Admin", "a@a.test", now, platformSystem);
        var targetAcc = TenantAccount.Create(TenantAccountId.New(), TenantIdentityUserId.New(), "Target", "t@a.test", now, platformSystem);
        ownerAcc.Activate(now, platformSystem);
        adminAcc.Activate(now, platformSystem);
        targetAcc.Activate(now, platformSystem);
        store.Accounts.AddRange([ownerAcc, adminAcc, targetAcc]);

        var ownerMem = TenantMembership.Create(TenantMembershipId.New(), ownerAcc.Id, tenantA, now, platformSystem, true);
        var adminMem = TenantMembership.Create(TenantMembershipId.New(), adminAcc.Id, tenantA, now, platformSystem, true);
        var targetMem = TenantMembership.Create(TenantMembershipId.New(), targetAcc.Id, tenantA, now, platformSystem, true);
        store.Memberships.AddRange([ownerMem, adminMem, targetMem]);

        var foreignRole = TenantRole.CreateTenantDefined(TenantRoleId.New(), tenantB, new TenantRoleCode("b_only"), "B Role", "Only for B", now, platformSystem);
        var tenantARole = TenantRole.CreateTenantDefined(TenantRoleId.New(), tenantA, new TenantRoleCode("academy_mgr"), "Academy Manager", "Manages academy", now, tenantAHuman);
        store.Roles.AddRange([foreignRole, tenantARole]);

        var assignHandler = new AssignTenantRoleCommandHandler(store, store, store, store, uow, currentActor, clock);
        var delegateHandler = new CreateTenantDelegationCommandHandler(store, store, store, uow, currentActor, clock);

        // 1. Foreign tenant role is rejected
        var crossTenantResult = await assignHandler.Handle(
            new(targetMem.Id.Value, foreignRole.Id.Value, TenantScopeType.Academy, academyA, AssigningMembershipId: adminMem.Id.Value),
            default);
        Assert.True(crossTenantResult.IsFailure);
        Assert.Equal(TenantIamErrorCodes.RoleNotAssignableToTenant.Value, crossTenantResult.Error.Code);

        // 2. Without delegation, human assignment is denied
        var noDelegation = await assignHandler.Handle(
            new(targetMem.Id.Value, tenantARole.Id.Value, TenantScopeType.Academy, academyA, AssigningMembershipId: adminMem.Id.Value),
            default);
        Assert.True(noDelegation.IsFailure);
        Assert.Equal(TenantIamErrorCodes.DelegationRequired.Value, noDelegation.Error.Code);

        // 3. Grant delegation -> human assignment succeeds
        var delegationRes = await delegateHandler.Handle(
            new(tenantA, ownerMem.Id.Value, adminMem.Id.Value, tenantARole.Id.Value, TenantScopeType.Tenant, tenantA, now, now.AddDays(10)),
            default);
        Assert.True(delegationRes.IsSuccess);

        var ok = await assignHandler.Handle(
            new(targetMem.Id.Value, tenantARole.Id.Value, TenantScopeType.Academy, academyA, AssigningMembershipId: adminMem.Id.Value),
            default);
        Assert.True(ok.IsSuccess);
    }

    [Fact]
    public async Task TenantAuthorizationService_fails_closed_on_membership_account_scope_and_expiry()
    {
        var now = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
        var tenantId = Guid.NewGuid();
        var academyId = Guid.NewGuid();
        var otherAcademyId = Guid.NewGuid();
        var platformSystem = new ActorReference(Guid.NewGuid(), ActorType.System, IdentityContext.Platform);
        var clock = new FakeClock(now);
        var store = new InMemoryTenantIamStore();

        var perm = TenantPermission.Create(
            TenantPermissionId.New(),
            new TenantPermissionCode(TenantPermissionCatalog.AcademiesSettingsRead),
            "Read Academy Settings",
            "Read settings",
            "academies",
            now,
            platformSystem);
        store.Permissions.Add(perm);

        var role = TenantRole.CreateSystemDefined(
            TenantRoleId.New(),
            new TenantRoleCode("academy_viewer"),
            "Academy Viewer",
            "Views academy settings",
            now,
            platformSystem);
        role.AddPermission(perm, now, platformSystem);
        store.Roles.Add(role);

        var acc = TenantAccount.Create(TenantAccountId.New(), TenantIdentityUserId.New(), "Admin", "a@t.test", now, platformSystem);
        acc.Activate(now, platformSystem);
        store.Accounts.Add(acc);

        var mem = TenantMembership.Create(TenantMembershipId.New(), acc.Id, tenantId, now, platformSystem, true);
        store.Memberships.Add(mem);

        var assignment = TenantRoleAssignment.Create(
            TenantRoleAssignmentId.New(),
            tenantId,
            mem.Id,
            role.Id,
            TenantScope.ForAcademy(academyId),
            now,
            now,
            now.AddHours(1),
            platformSystem,
            activateImmediately: true);
        store.Assignments.Add(assignment);

        var authz = new TenantAuthorizationService(store, store, store, store, store, clock);

        Assert.True((await authz.AuthorizeAsync(new(acc.Id, mem.Id, tenantId, TenantPermissionCatalog.AcademiesSettingsRead, TenantScope.ForAcademy(academyId)))).IsAllowed);
        Assert.False((await authz.AuthorizeAsync(new(acc.Id, mem.Id, tenantId, TenantPermissionCatalog.AcademiesSettingsRead, TenantScope.ForAcademy(otherAcademyId)))).IsAllowed);

        mem.Suspend(now.AddMinutes(5), platformSystem);
        Assert.False((await authz.AuthorizeAsync(new(acc.Id, mem.Id, tenantId, TenantPermissionCatalog.AcademiesSettingsRead, TenantScope.ForAcademy(academyId)))).IsAllowed);
        mem.Reactivate(now.AddMinutes(6), platformSystem);

        clock.UtcNow = now.AddHours(1);
        Assert.False((await authz.AuthorizeAsync(new(acc.Id, mem.Id, tenantId, TenantPermissionCatalog.AcademiesSettingsRead, TenantScope.ForAcademy(academyId)))).IsAllowed);
    }
}
