using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Application.Platform.Authorization;
using Cohesio.IAM.Application.Platform.Delegations;
using Cohesio.IAM.Application.Platform.Delegations.Create;
using Cohesio.IAM.Application.Platform.Errors;
using Cohesio.IAM.Application.Platform.Operators;
using Cohesio.IAM.Application.Platform.Operators.Activate;
using Cohesio.IAM.Application.Platform.Operators.Create;
using Cohesio.IAM.Application.Platform.RoleAssignments;
using Cohesio.IAM.Application.Platform.RoleAssignments.Assign;
using Cohesio.IAM.Application.Platform.Roles;
using Cohesio.IAM.Application.Platform.Roles.Create;
using Cohesio.IAM.Domain.Platform.Delegations;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Platform.RoleAssignments;
using Cohesio.IAM.Domain.Platform.Roles;
using Cohesio.IAM.Domain.Platform.Scopes;

namespace Cohesio.IAM.Application.Tests.Platform;

public sealed class PlatformIamApplicationTests
{
    private sealed class FakeClock(DateTimeOffset initialUtc) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = initialUtc;
    }

    private sealed class FakeCurrentActor(ActorReference? actor) : ICurrentActor
    {
        public ActorReference? Actor { get; set; } = actor;
    }

    private sealed class FakeUnitOfWork : IPlatformIamUnitOfWork
    {
        public int SaveCount { get; private set; }

        public Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.FromResult(Result.Success());
        }
    }

    private sealed class InMemoryPlatformIamStore :
        IPlatformOperatorRepository,
        IPlatformPermissionRepository,
        IPlatformRoleRepository,
        IPlatformRoleAssignmentRepository,
        IPlatformAuthorizationDelegationRepository
    {
        public List<PlatformOperator> Operators { get; } = [];
        public List<PlatformPermission> Permissions { get; } = [];
        public List<PlatformRole> Roles { get; } = [];
        public List<PlatformRoleAssignment> Assignments { get; } = [];
        public List<PlatformAuthorizationDelegation> Delegations { get; } = [];

        Task<PlatformOperator?> IPlatformOperatorRepository.GetByIdAsync(PlatformOperatorId id, CancellationToken _) =>
            Task.FromResult(Operators.SingleOrDefault(x => x.Id == id));

        Task<PlatformOperator?> IPlatformOperatorRepository.GetByIdentityUserIdAsync(PlatformIdentityUserId id, CancellationToken _) =>
            Task.FromResult(Operators.SingleOrDefault(x => x.IdentityUserId == id));

        Task<bool> IPlatformOperatorRepository.ExistsByIdentityUserIdAsync(PlatformIdentityUserId id, CancellationToken _) =>
            Task.FromResult(Operators.Any(x => x.IdentityUserId == id));

        Task<(IReadOnlyList<PlatformOperator> Items, int TotalCount)> IPlatformOperatorRepository.ListAsync(
            int pageNumber, int pageSize, PlatformOperatorStatus? status, CancellationToken _)
        {
            var filtered = status.HasValue ? Operators.Where(x => x.Status == status.Value).ToList() : Operators.ToList();
            return Task.FromResult<(IReadOnlyList<PlatformOperator>, int)>((filtered.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList(), filtered.Count));
        }

        Task IPlatformOperatorRepository.AddAsync(PlatformOperator entity, CancellationToken _)
        {
            Operators.Add(entity);
            return Task.CompletedTask;
        }

        Task<PlatformPermission?> IPlatformPermissionRepository.GetByIdAsync(PlatformPermissionId id, CancellationToken _) =>
            Task.FromResult(Permissions.SingleOrDefault(x => x.Id == id));

        Task<PlatformPermission?> IPlatformPermissionRepository.GetByCodeAsync(PlatformPermissionCode code, CancellationToken _) =>
            Task.FromResult(Permissions.SingleOrDefault(x => x.Code == code));

        Task<IReadOnlyList<PlatformPermission>> IPlatformPermissionRepository.GetByIdsAsync(
            IReadOnlyCollection<PlatformPermissionId> ids, CancellationToken _) =>
            Task.FromResult<IReadOnlyList<PlatformPermission>>(Permissions.Where(x => ids.Contains(x.Id)).ToList());

        Task IPlatformPermissionRepository.AddAsync(PlatformPermission entity, CancellationToken _)
        {
            Permissions.Add(entity);
            return Task.CompletedTask;
        }

        Task<PlatformRole?> IPlatformRoleRepository.GetByIdAsync(PlatformRoleId id, CancellationToken _) =>
            Task.FromResult(Roles.SingleOrDefault(x => x.Id == id));

        Task<PlatformRole?> IPlatformRoleRepository.GetByCodeAsync(PlatformRoleCode code, CancellationToken _) =>
            Task.FromResult(Roles.SingleOrDefault(x => x.Code == code));

        Task<bool> IPlatformRoleRepository.ExistsByCodeAsync(PlatformRoleCode code, CancellationToken _) =>
            Task.FromResult(Roles.Any(x => x.Code == code));

        Task<IReadOnlyList<PlatformRole>> IPlatformRoleRepository.GetByIdsAsync(
            IReadOnlyCollection<PlatformRoleId> ids, CancellationToken _) =>
            Task.FromResult<IReadOnlyList<PlatformRole>>(Roles.Where(x => ids.Contains(x.Id)).ToList());

        Task<(IReadOnlyList<PlatformRole> Items, int TotalCount)> IPlatformRoleRepository.ListAsync(
            int pageNumber, int pageSize, PlatformRoleStatus? status, CancellationToken _)
        {
            var filtered = status.HasValue ? Roles.Where(x => x.Status == status.Value).ToList() : Roles.ToList();
            return Task.FromResult<(IReadOnlyList<PlatformRole>, int)>((filtered.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList(), filtered.Count));
        }

        Task IPlatformRoleRepository.AddAsync(PlatformRole entity, CancellationToken _)
        {
            Roles.Add(entity);
            return Task.CompletedTask;
        }

        Task<PlatformRoleAssignment?> IPlatformRoleAssignmentRepository.GetByIdAsync(PlatformRoleAssignmentId id, CancellationToken _) =>
            Task.FromResult(Assignments.SingleOrDefault(x => x.Id == id));

        Task<IReadOnlyList<PlatformRoleAssignment>> IPlatformRoleAssignmentRepository.GetByOperatorIdAsync(PlatformOperatorId id, CancellationToken _) =>
            Task.FromResult<IReadOnlyList<PlatformRoleAssignment>>(Assignments.Where(x => x.OperatorId == id).ToList());

        Task IPlatformRoleAssignmentRepository.AddAsync(PlatformRoleAssignment entity, CancellationToken _)
        {
            Assignments.Add(entity);
            return Task.CompletedTask;
        }

        Task<PlatformAuthorizationDelegation?> IPlatformAuthorizationDelegationRepository.GetByIdAsync(
            PlatformAuthorizationDelegationId id, CancellationToken _) =>
            Task.FromResult(Delegations.SingleOrDefault(x => x.Id == id));

        Task<IReadOnlyList<PlatformAuthorizationDelegation>> IPlatformAuthorizationDelegationRepository.GetByDelegateOperatorIdAsync(
            PlatformOperatorId id, CancellationToken _) =>
            Task.FromResult<IReadOnlyList<PlatformAuthorizationDelegation>>(Delegations.Where(x => x.DelegateOperatorId == id).ToList());

        Task IPlatformAuthorizationDelegationRepository.AddAsync(PlatformAuthorizationDelegation entity, CancellationToken _)
        {
            Delegations.Add(entity);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task Human_role_assignment_requires_matching_active_delegation()
    {
        var now = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
        var clock = new FakeClock(now);
        var systemActor = new ActorReference(Guid.NewGuid(), ActorType.System, IdentityContext.Platform);
        var humanActor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Platform);
        var currentActor = new FakeCurrentActor(systemActor);
        var store = new InMemoryPlatformIamStore();
        var uow = new FakeUnitOfWork();

        var createOp = new CreatePlatformOperatorCommandHandler(store, uow, currentActor, clock);
        var activateOp = new ActivatePlatformOperatorCommandHandler(store, uow, currentActor, clock);
        var createRole = new CreatePlatformRoleCommandHandler(store, uow, currentActor, clock);
        var createDelegation = new CreatePlatformDelegationCommandHandler(store, store, store, uow, currentActor, clock);
        var assignRole = new AssignPlatformRoleCommandHandler(store, store, store, store, uow, currentActor, clock);

        var ownerId = (await createOp.Handle(new(Guid.NewGuid(), "Owner"), default)).Value;
        var adminId = (await createOp.Handle(new(Guid.NewGuid(), "Admin"), default)).Value;
        var targetId = (await createOp.Handle(new(Guid.NewGuid(), "Support"), default)).Value;
        await activateOp.Handle(new(ownerId), default);
        await activateOp.Handle(new(adminId), default);
        await activateOp.Handle(new(targetId), default);

        var roleId = (await createRole.Handle(new("platform_support", "Support", "Support role"), default)).Value;
        var tenantId = Guid.NewGuid();

        // Switch to Human actor without delegation -> must fail with DelegationRequired
        currentActor.Actor = humanActor;
        var deniedResult = await assignRole.Handle(
            new(targetId, roleId, PlatformScopeType.Tenant, tenantId, AssigningOperatorId: adminId),
            default);

        Assert.True(deniedResult.IsFailure);
        Assert.Equal(PlatformIamErrorCodes.DelegationRequired.Value, deniedResult.Error.Code);

        // Grant delegation from Owner -> Admin for that role and tenant scope
        var delegationResult = await createDelegation.Handle(
            new(ownerId, adminId, roleId, PlatformScopeType.Tenant, tenantId, now, now.AddDays(30)),
            default);
        Assert.True(delegationResult.IsSuccess);

        // Now Human assignment succeeds and links the delegation
        var allowedResult = await assignRole.Handle(
            new(targetId, roleId, PlatformScopeType.Tenant, tenantId, AssigningOperatorId: adminId),
            default);

        Assert.True(allowedResult.IsSuccess);
        var assignment = Assert.Single(store.Assignments);
        Assert.Equal(delegationResult.Value, assignment.DelegationId?.Value);
    }

    [Fact]
    public async Task PlatformAuthorizationService_enforces_operator_role_scope_and_expiration_fail_closed()
    {
        var now = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
        var clock = new FakeClock(now);
        var systemActor = new ActorReference(Guid.NewGuid(), ActorType.System, IdentityContext.Platform);
        var store = new InMemoryPlatformIamStore();

        var perm = PlatformPermission.Create(
            PlatformPermissionId.New(),
            new PlatformPermissionCode(PlatformPermissionCatalog.TenantsView),
            "View Tenants",
            "View tenant metadata",
            "tenants",
            PlatformPermissionRiskLevel.Low,
            now,
            systemActor);
        store.Permissions.Add(perm);

        var role = PlatformRole.Create(
            PlatformRoleId.New(),
            new PlatformRoleCode("support_viewer"),
            "Support Viewer",
            "Read-only tenant viewer",
            false,
            now,
            systemActor);
        role.AddPermission(perm, now, systemActor);
        store.Roles.Add(role);

        var op = PlatformOperator.Create(
            PlatformOperatorId.New(),
            PlatformIdentityUserId.New(),
            "Operator",
            now,
            systemActor);
        op.Activate(now, systemActor);
        store.Operators.Add(op);

        var tenantId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();
        var assignment = PlatformRoleAssignment.Create(
            PlatformRoleAssignmentId.New(),
            op.Id,
            role.Id,
            PlatformScope.Tenant(tenantId),
            now,
            now,
            now.AddHours(2),
            systemActor,
            activateImmediately: true);
        store.Assignments.Add(assignment);

        var evaluator = new PlatformAuthorizationService(store, store, store, store, clock);

        // 1. Authorized for exact tenant scope within effective window
        var allowed = await evaluator.AuthorizeAsync(new(op.Id, PlatformPermissionCatalog.TenantsView, PlatformScope.Tenant(tenantId)));
        Assert.True(allowed.IsAllowed);
        Assert.Equal(assignment.Id, allowed.MatchedAssignmentId);

        // 2. Denied for different tenant
        var wrongTenant = await evaluator.AuthorizeAsync(new(op.Id, PlatformPermissionCatalog.TenantsView, PlatformScope.Tenant(otherTenantId)));
        Assert.False(wrongTenant.IsAllowed);

        // 3. Denied for ungranted permission
        var wrongPerm = await evaluator.AuthorizeAsync(new(op.Id, PlatformPermissionCatalog.TenantsManage, PlatformScope.Tenant(tenantId)));
        Assert.False(wrongPerm.IsAllowed);

        // 4. Denied when role is deactivated
        role.Deactivate(now.AddMinutes(5), systemActor);
        var inactiveRole = await evaluator.AuthorizeAsync(new(op.Id, PlatformPermissionCatalog.TenantsView, PlatformScope.Tenant(tenantId)));
        Assert.False(inactiveRole.IsAllowed);
        role.Reactivate(now.AddMinutes(6), systemActor);

        // 5. Denied when operator is suspended
        op.Suspend(now.AddMinutes(10), systemActor);
        var suspendedOp = await evaluator.AuthorizeAsync(new(op.Id, PlatformPermissionCatalog.TenantsView, PlatformScope.Tenant(tenantId)));
        Assert.False(suspendedOp.IsAllowed);
        op.Reactivate(now.AddMinutes(11), systemActor);

        // 6. Denied immediately when clock passes EffectiveUntilUtc (no background job needed)
        clock.UtcNow = now.AddHours(2);
        var expired = await evaluator.AuthorizeAsync(new(op.Id, PlatformPermissionCatalog.TenantsView, PlatformScope.Tenant(tenantId)));
        Assert.False(expired.IsAllowed);
    }
}
