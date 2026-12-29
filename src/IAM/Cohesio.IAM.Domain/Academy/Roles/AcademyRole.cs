using System;
using System.Collections.Generic;
using System.Linq;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Domain.Academy.Roles.Events;

namespace Cohesio.IAM.Domain.Academy.Roles;

/// <summary>
/// Represents an Academy-local role definition with explicit protection for system/protected roles.
/// </summary>
public sealed class AcademyRole : AggregateRoot<AcademyRoleId>
{
    private readonly List<AcademyRolePermission> _permissions = [];

    private AcademyRole() : base(default)
    {
        Code = null!;
        Name = string.Empty;
        Description = string.Empty;
    }

    private AcademyRole(
        AcademyRoleId id,
        Guid academyId,
        AcademyRoleCode code,
        string name,
        string description,
        bool isSystemRole,
        bool isProtected)
        : base(id)
    {
        AcademyId = academyId;
        Code = code;
        Name = name;
        Description = description;
        IsSystemRole = isSystemRole;
        IsProtected = isProtected;
        Status = AcademyRoleStatus.Active;
        Version = 1;
    }

    public Guid AcademyId { get; private set; }
    public AcademyRoleCode Code { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public bool IsSystemRole { get; private set; }
    public bool IsProtected { get; private set; }
    public AcademyRoleStatus Status { get; private set; }
    public long Version { get; private set; }

    public IReadOnlyCollection<AcademyRolePermission> Permissions => _permissions.AsReadOnly();

    public bool IsActive => Status == AcademyRoleStatus.Active;

    public static AcademyRole Create(
        AcademyRoleId id,
        Guid academyId,
        AcademyRoleCode code,
        string name,
        string description,
        bool isSystemRole,
        bool isProtected,
        DateTimeOffset createdAtUtc,
        ActorReference createdBy)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Academy role ID cannot be empty.", nameof(id));
        if (academyId == Guid.Empty)
            throw new ArgumentException("Academy ID cannot be empty.", nameof(academyId));
        ArgumentNullException.ThrowIfNull(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        EnsureAcademyActor(createdBy, academyId);

        if ((isSystemRole || isProtected) && createdBy.ActorType != ActorType.System)
            throw new DomainRuleViolationException("System or protected Academy roles can only be created by a System actor.");

        var utcNow = createdAtUtc.ToUniversalTime();
        var role = new AcademyRole(id, academyId, code, name.Trim(), description.Trim(), isSystemRole, isProtected);
        role.SetCreatedAudit(utcNow, createdBy);
        role.RaiseDomainEvent(new AcademyRoleCreated(id, academyId, code, isSystemRole, isProtected, createdBy, utcNow));

        return role;
    }

    public void AddPermission(AcademyPermission permission, DateTimeOffset addedAtUtc, ActorReference actor)
    {
        ArgumentNullException.ThrowIfNull(permission);
        EnsureCanMutate(actor);

        if (!permission.IsActive)
            throw new DomainRuleViolationException($"Academy permission '{permission.Code}' is inactive.");

        if (_permissions.Any(p => p.AcademyPermissionId == permission.Id))
            throw new DomainRuleViolationException($"Academy role '{Code}' already contains permission '{permission.Code}'.");

        var utcNow = addedAtUtc.ToUniversalTime();
        _permissions.Add(new AcademyRolePermission(Id, permission.Id, utcNow));
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
    }

    public void RemovePermission(AcademyPermissionId permissionId, DateTimeOffset removedAtUtc, ActorReference actor)
    {
        if (permissionId.IsEmpty)
            throw new ArgumentException("Academy permission ID cannot be empty.", nameof(permissionId));
        EnsureCanMutate(actor);

        var existing = _permissions.FirstOrDefault(p => p.AcademyPermissionId == permissionId)
            ?? throw new DomainRuleViolationException($"Academy role '{Code}' does not contain permission '{permissionId.Value}'.");

        _permissions.Remove(existing);
        Version = checked(Version + 1);
        SetModifiedAudit(removedAtUtc.ToUniversalTime(), actor);
    }

    public void Deactivate(DateTimeOffset deactivatedAtUtc, ActorReference actor)
    {
        EnsureCanMutate(actor);

        if (Status == AcademyRoleStatus.Inactive)
            throw new DomainRuleViolationException($"Academy role '{Code}' is already inactive.");

        var utcNow = deactivatedAtUtc.ToUniversalTime();
        Status = AcademyRoleStatus.Inactive;
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new AcademyRoleDeactivated(Id, AcademyId, actor, utcNow));
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc, ActorReference actor)
    {
        EnsureCanMutate(actor);

        if (Status == AcademyRoleStatus.Active)
            throw new DomainRuleViolationException($"Academy role '{Code}' is already active.");

        Status = AcademyRoleStatus.Active;
        Version = checked(Version + 1);
        SetModifiedAudit(reactivatedAtUtc.ToUniversalTime(), actor);
    }

    public bool HasPermission(AcademyPermissionId permissionId) =>
        _permissions.Any(p => p.AcademyPermissionId == permissionId);

    private void EnsureCanMutate(ActorReference actor)
    {
        EnsureAcademyActor(actor, AcademyId);

        if (IsProtected && actor.ActorType != ActorType.System)
            throw new DomainRuleViolationException($"Protected Academy role '{Code}' cannot be modified through ordinary operations.");
    }

    private static void EnsureAcademyActor(ActorReference actor, Guid academyId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.IdentityContext != IdentityContext.Academy || actor.ContextId != academyId)
            throw new DomainRuleViolationException("Academy role operations require an actor belonging to the same Academy.");
    }
}
