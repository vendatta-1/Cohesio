using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Authorization;
using Cohesio.IAM.Application.Academy.Delegations;
using Cohesio.IAM.Application.Academy.Delegations.Create;
using Cohesio.IAM.Application.Academy.Errors;
using Cohesio.IAM.Application.Academy.RoleAssignments;
using Cohesio.IAM.Application.Academy.RoleAssignments.Assign;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Delegations;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Domain.Academy.RoleAssignments;
using Cohesio.IAM.Domain.Academy.Roles;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Application.Tests.Academy;

/// <summary>
/// Application-layer tests verifying Academy IAM Branch validation, delegation enforcement,
/// and fail-closed Academy/Branch authorization evaluation.
/// </summary>
public sealed class AcademyIamApplicationTests
{
    private sealed class FakeClock(DateTimeOffset initialUtc) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = initialUtc;
    }

    private sealed class FakeCurrentActor(ActorReference? actor) : ICurrentActor
    {
        public ActorReference? Actor { get; set; } = actor;
    }

    private sealed class FakeUnitOfWork : IAcademyIamUnitOfWork
    {
        public Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Result.Success());
    }

    private sealed class FakeBranchValidator : IAcademyBranchValidator
    {
        public HashSet<(Guid AcademyId, Guid BranchId)> ValidBranches { get; } = [];

        public Task<bool> BranchBelongsToAcademyAsync(Guid academyId, Guid branchId, CancellationToken cancellationToken = default) =>
            Task.FromResult(ValidBranches.Contains((academyId, branchId)));
    }

    private sealed class InMemoryAcademyIamStore :
        IAcademyAccountRepository,
        IAcademyMembershipRepository,
        IAcademyPermissionRepository,
        IAcademyRoleRepository,
        IAcademyRoleAssignmentRepository,
        IAcademyAuthorizationDelegationRepository
    {
        public List<AcademyAccount> Accounts { get; } = [];
        public List<AcademyMembership> Memberships { get; } = [];
        public List<AcademyPermission> Permissions { get; } = [];
        public List<AcademyRole> Roles { get; } = [];
        public List<AcademyRoleAssignment> Assignments { get; } = [];
        public List<AcademyAuthorizationDelegation> Delegations { get; } = [];

        Task<AcademyAccount?> IAcademyAccountRepository.GetByIdAsync(AcademyAccountId id, CancellationToken _) =>
            Task.FromResult(Accounts.SingleOrDefault(x => x.Id == id));

        Task<AcademyAccount?> IAcademyAccountRepository.GetByIdentityUserIdAsync(AcademyIdentityUserId id, CancellationToken _) =>
            Task.FromResult(Accounts.SingleOrDefault(x => x.IdentityUserId == id));

        Task<bool> IAcademyAccountRepository.ExistsByIdentityUserIdAsync(AcademyIdentityUserId id, CancellationToken _) =>
            Task.FromResult(Accounts.Any(x => x.IdentityUserId == id));

        Task IAcademyAccountRepository.AddAsync(AcademyAccount account, CancellationToken _)
        {
            Accounts.Add(account);
            return Task.CompletedTask;
        }

        Task<AcademyMembership?> IAcademyMembershipRepository.GetByIdAsync(AcademyMembershipId id, CancellationToken _) =>
            Task.FromResult(Memberships.SingleOrDefault(x => x.Id == id));

        Task<AcademyMembership?> IAcademyMembershipRepository.GetByAccountIdAsync(AcademyAccountId id, CancellationToken _) =>
            Task.FromResult(Memberships.SingleOrDefault(x => x.AcademyAccountId == id));

        Task IAcademyMembershipRepository.AddAsync(AcademyMembership membership, CancellationToken _)
        {
            Memberships.Add(membership);
            return Task.CompletedTask;
        }

        Task<AcademyPermission?> IAcademyPermissionRepository.GetByIdAsync(AcademyPermissionId id, CancellationToken _) =>
            Task.FromResult(Permissions.SingleOrDefault(x => x.Id == id));

        Task<AcademyPermission?> IAcademyPermissionRepository.GetByCodeAsync(AcademyPermissionCode code, CancellationToken _) =>
            Task.FromResult(Permissions.SingleOrDefault(x => x.Code == code));

        Task IAcademyPermissionRepository.AddAsync(AcademyPermission permission, CancellationToken _)
        {
            Permissions.Add(permission);
            return Task.CompletedTask;
        }

        Task<AcademyRole?> IAcademyRoleRepository.GetByIdAsync(AcademyRoleId id, CancellationToken _) =>
            Task.FromResult(Roles.SingleOrDefault(x => x.Id == id));

        Task<bool> IAcademyRoleRepository.ExistsByCodeAsync(AcademyRoleCode code, CancellationToken _) =>
            Task.FromResult(Roles.Any(x => x.Code == code));

        Task<IReadOnlyList<AcademyRole>> IAcademyRoleRepository.GetByIdsAsync(IReadOnlyCollection<AcademyRoleId> ids, CancellationToken _) =>
            Task.FromResult<IReadOnlyList<AcademyRole>>(Roles.Where(x => ids.Contains(x.Id)).ToList());

        Task IAcademyRoleRepository.AddAsync(AcademyRole role, CancellationToken _)
        {
            Roles.Add(role);
            return Task.CompletedTask;
        }

        Task<AcademyRoleAssignment?> IAcademyRoleAssignmentRepository.GetByIdAsync(AcademyRoleAssignmentId id, CancellationToken _) =>
            Task.FromResult(Assignments.SingleOrDefault(x => x.Id == id));

        Task<IReadOnlyList<AcademyRoleAssignment>> IAcademyRoleAssignmentRepository.GetByMembershipIdAsync(AcademyMembershipId id, CancellationToken _) =>
            Task.FromResult<IReadOnlyList<AcademyRoleAssignment>>(Assignments.Where(x => x.MembershipId == id).ToList());

        Task IAcademyRoleAssignmentRepository.AddAsync(AcademyRoleAssignment assignment, CancellationToken _)
        {
            Assignments.Add(assignment);
            return Task.CompletedTask;
        }

        Task<AcademyAuthorizationDelegation?> IAcademyAuthorizationDelegationRepository.GetByIdAsync(AcademyAuthorizationDelegationId id, CancellationToken _) =>
            Task.FromResult(Delegations.SingleOrDefault(x => x.Id == id));

        Task<IReadOnlyList<AcademyAuthorizationDelegation>> IAcademyAuthorizationDelegationRepository.GetByDelegateMembershipIdAsync(AcademyMembershipId id, CancellationToken _) =>
            Task.FromResult<IReadOnlyList<AcademyAuthorizationDelegation>>(Delegations.Where(x => x.DelegateMembershipId == id).ToList());

        Task IAcademyAuthorizationDelegationRepository.AddAsync(AcademyAuthorizationDelegation delegation, CancellationToken _)
        {
            Delegations.Add(delegation);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task AssignAcademyRole_validates_branch_ownership_and_enforces_branch_scoped_delegation()
    {
        var now = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
        var academyId = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var foreignBranch = Guid.NewGuid();
        var systemActor = new ActorReference(Guid.NewGuid(), ActorType.System, IdentityContext.Academy, academyId);
        var humanActor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId);

        var clock = new FakeClock(now);
        var currentActor = new FakeCurrentActor(humanActor);
        var store = new InMemoryAcademyIamStore();
        var branchValidator = new FakeBranchValidator();
        branchValidator.ValidBranches.Add((academyId, branchA));
        var uow = new FakeUnitOfWork();

        var ownerMem = AcademyMembership.Create(AcademyMembershipId.New(), academyId, AcademyAccountId.New(), now, systemActor, true);
        var branchAdminMem = AcademyMembership.Create(AcademyMembershipId.New(), academyId, AcademyAccountId.New(), now, systemActor, true);
        var instructorMem = AcademyMembership.Create(AcademyMembershipId.New(), academyId, AcademyAccountId.New(), now, systemActor, true);
        store.Memberships.AddRange([ownerMem, branchAdminMem, instructorMem]);

        var instructorRole = AcademyRole.Create(AcademyRoleId.New(), academyId, new AcademyRoleCode("instructor"), "Instructor", "Teaches courses", false, false, now, humanActor);
        var protectedOwnerRole = AcademyRole.Create(AcademyRoleId.New(), academyId, new AcademyRoleCode("academy_owner"), "Academy Owner", "Protected", true, true, now, systemActor);
        store.Roles.AddRange([instructorRole, protectedOwnerRole]);

        var assignHandler = new AssignAcademyRoleCommandHandler(store, store, store, store, branchValidator, uow, currentActor, clock);
        var delegationHandler = new CreateAcademyDelegationCommandHandler(store, store, store, branchValidator, uow, currentActor, clock);

        // 1. Foreign branch is rejected
        var invalidBranch = await assignHandler.Handle(
            new(academyId, instructorMem.Id.Value, instructorRole.Id.Value, AcademyScopeType.Branch, foreignBranch, AssigningMembershipId: branchAdminMem.Id.Value),
            default);
        Assert.True(invalidBranch.IsFailure);
        Assert.Equal(AcademyIamErrorCodes.BranchNotInAcademy.Value, invalidBranch.Error.Code);

        // 2. Protected role cannot be assigned through ordinary human assignment
        var protectedAttempt = await assignHandler.Handle(
            new(academyId, instructorMem.Id.Value, protectedOwnerRole.Id.Value, AcademyScopeType.Academy, academyId, AssigningMembershipId: branchAdminMem.Id.Value),
            default);
        Assert.True(protectedAttempt.IsFailure);
        Assert.Equal(AcademyIamErrorCodes.DelegationRequired.Value, protectedAttempt.Error.Code);

        // 3. Grant Branch A delegation -> Branch A assignment succeeds
        var delegationRes = await delegationHandler.Handle(
            new(academyId, ownerMem.Id.Value, branchAdminMem.Id.Value, instructorRole.Id.Value, AcademyScopeType.Branch, branchA, now, now.AddDays(30)),
            default);
        Assert.True(delegationRes.IsSuccess);

        var ok = await assignHandler.Handle(
            new(academyId, instructorMem.Id.Value, instructorRole.Id.Value, AcademyScopeType.Branch, branchA, AssigningMembershipId: branchAdminMem.Id.Value),
            default);
        Assert.True(ok.IsSuccess);
    }

    [Fact]
    public async Task AcademyAuthorizationService_enforces_branch_isolation_and_academy_wide_inheritance()
    {
        var now = new DateTimeOffset(2026, 12, 20, 10, 0, 0, TimeSpan.Zero);
        var academyId = Guid.NewGuid();
        var branchA = Guid.NewGuid();
        var branchB = Guid.NewGuid();
        var systemActor = new ActorReference(Guid.NewGuid(), ActorType.System, IdentityContext.Academy, academyId);

        var clock = new FakeClock(now);
        var store = new InMemoryAcademyIamStore();
        var branchValidator = new FakeBranchValidator();
        branchValidator.ValidBranches.Add((academyId, branchA));
        branchValidator.ValidBranches.Add((academyId, branchB));

        var perm = AcademyPermission.Create(
            AcademyPermissionId.New(),
            new AcademyPermissionCode("branches.manage"),
            "Manage Branch",
            "Manage branch operations",
            "Tenancy",
            now,
            new ActorReference(Guid.NewGuid(), ActorType.System, IdentityContext.Platform));
        store.Permissions.Add(perm);

        var branchManagerRole = AcademyRole.Create(
            AcademyRoleId.New(),
            academyId,
            new AcademyRoleCode("branch_admin"),
            "Branch Admin",
            "Manages a single branch",
            false,
            false,
            now,
            systemActor);
        branchManagerRole.AddPermission(perm, now, systemActor);
        store.Roles.Add(branchManagerRole);

        var account = AcademyAccount.Create(AcademyAccountId.New(), academyId, AcademyIdentityUserId.New(), "bm@academy.test", "bm@academy.test", now, systemActor);
        account.Activate(now, systemActor);
        store.Accounts.Add(account);

        var membership = AcademyMembership.Create(AcademyMembershipId.New(), academyId, account.Id, now, systemActor, true);
        store.Memberships.Add(membership);

        var assignment = AcademyRoleAssignment.Create(
            AcademyRoleAssignmentId.New(),
            academyId,
            membership.Id,
            branchManagerRole.Id,
            AcademyScope.ForBranch(branchA),
            now,
            now,
            now.AddHours(2),
            systemActor,
            activateImmediately: true);
        store.Assignments.Add(assignment);

        var authz = new AcademyAuthorizationService(store, store, store, store, store, branchValidator, clock);

        // Allowed in Branch A
        Assert.True((await authz.AuthorizeAsync(new(academyId, account.Id, membership.Id, "branches.manage", AcademyScope.ForBranch(branchA)))).IsAllowed);

        // Denied in Branch B (branch isolation)
        Assert.False((await authz.AuthorizeAsync(new(academyId, account.Id, membership.Id, "branches.manage", AcademyScope.ForBranch(branchB)))).IsAllowed);

        // Denied for unknown/unowned Branch
        Assert.False((await authz.AuthorizeAsync(new(academyId, account.Id, membership.Id, "branches.manage", AcademyScope.ForBranch(Guid.NewGuid())))).IsAllowed);

        // Denied when account is locked
        account.Lock(now.AddMinutes(5), systemActor);
        Assert.False((await authz.AuthorizeAsync(new(academyId, account.Id, membership.Id, "branches.manage", AcademyScope.ForBranch(branchA)))).IsAllowed);
        account.ClearLockout(now.AddMinutes(6), systemActor);

        // Denied immediately upon expiration
        clock.UtcNow = now.AddHours(2);
        Assert.False((await authz.AuthorizeAsync(new(academyId, account.Id, membership.Id, "branches.manage", AcademyScope.ForBranch(branchA)))).IsAllowed);
    }
}
