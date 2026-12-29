using System;
using System.Collections.Generic;
using System.Linq;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Domain.Tenant.Roles.Events;

namespace Cohesio.IAM.Domain.Tenant.Roles;

/// <summary>
/// Represents a named collection of Tenant administrative permissions.
/// SystemDefined roles apply to all Tenants and cannot be modified by ordinary Tenant administrators.
/// TenantDefined roles belong strictly to one Tenant and cannot be assigned in another Tenant.
/// </summary>
public sealed class TenantRole : AggregateRoot<TenantRoleId>
{
    private readonly List<TenantRolePermission> _permissions = [];

    private TenantRole() : base(default)
    {
        Code = null!;
        Name = string.Empty;
        Description = string.Empty;
    }

    private TenantRole(
        TenantRoleId id,
        Guid? tenantId,
        TenantRoleCode code,
        string name,
        string description,
        TenantRoleOrigin origin)
        : base(id)
    {
        TenantId = tenantId;
        Code = code;
        Name = name;
        Description = description;
        Origin = origin;
        Status = TenantRoleStatus.Active;
        Version = 1;
    }

    public Guid? TenantId { get; private set; }
    public TenantRoleCode Code { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public TenantRoleOrigin Origin { get; private set; }
    public TenantRoleStatus Status { get; private set; }
    public long Version { get; private set; }

    public IReadOnlyCollection<TenantRolePermission> Permissions => _permissions.AsReadOnly();

    public bool IsActive => Status == TenantRoleStatus.Active;

    public bool IsAssignableToTenant(Guid tenantId) =>
        tenantId != Guid.Empty &&
        (Origin == TenantRoleOrigin.SystemDefined || TenantId == tenantId);

    public static TenantRole CreateSystemDefined(
        TenantRoleId id,
        TenantRoleCode code,
        string name,
        string description,
        DateTimeOffset createdAtUtc,
        ActorReference createdBy)
    {
        if (createdBy is null)
            throw new ArgumentNullException(nameof(createdBy));
        if (createdBy.IdentityContext != IdentityContext.Platform)
            throw new DomainRuleViolationException("Only Platform governance actors can create system-defined Tenant roles.");

        return CreateInternal(id, null, code, name, description, TenantRoleOrigin.SystemDefined, createdAtUtc, createdBy);
    }

    public static TenantRole CreateTenantDefined(
        TenantRoleId id,
        Guid tenantId,
        TenantRoleCode code,
        string name,
        string description,
        DateTimeOffset createdAtUtc,
        ActorReference createdBy)
    {
        if (tenantId == Guid.Empty)
            throw new DomainRuleViolationException("Tenant-defined roles require a valid owning TenantId.");

        EnsureCanModifyTenantRole(createdBy, TenantRoleOrigin.TenantDefined, tenantId);
        return CreateInternal(id, tenantId, code, name, description, TenantRoleOrigin.TenantDefined, createdAtUtc, createdBy);
    }

    public void AddPermission(TenantPermission permission, DateTimeOffset assignedAtUtc, ActorReference actor)
    {
        ArgumentNullException.ThrowIfNull(permission);
        EnsureCanModifyTenantRole(actor, Origin, TenantId);

        if (!permission.IsActive)
            throw new DomainRuleViolationException($"Permission '{permission.Code}' is inactive and cannot be added.");

        if (_permissions.Any(p => p.PermissionId == permission.Id))
            throw new DomainRuleViolationException($"Tenant role '{Code}' already contains permission '{permission.Code}'.");

        var utcNow = assignedAtUtc.ToUniversalTime();
        _permissions.Add(new TenantRolePermission(Id, permission.Id, utcNow));
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new TenantRoleUpdated(Id, TenantId, actor, utcNow));
    }

    public void RemovePermission(TenantPermissionId permissionId, DateTimeOffset removedAtUtc, ActorReference actor)
    {
        if (permissionId.IsEmpty)
            throw new ArgumentException("Tenant permission ID cannot be empty.", nameof(permissionId));
        EnsureCanModifyTenantRole(actor, Origin, TenantId);

        var existing = _permissions.FirstOrDefault(p => p.PermissionId == permissionId)
            ?? throw new DomainRuleViolationException($"Tenant role '{Code}' does not contain permission '{permissionId.Value}'.");

        _permissions.Remove(existing);
        Version = checked(Version + 1);

        var utcNow = removedAtUtc.ToUniversalTime();
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new TenantRoleUpdated(Id, TenantId, actor, utcNow));
    }

    public void Deactivate(DateTimeOffset deactivatedAtUtc, ActorReference actor)
    {
        EnsureCanModifyTenantRole(actor, Origin, TenantId);

        if (Status == TenantRoleStatus.Inactive)
            throw new DomainRuleViolationException($"Tenant role '{Code}' is already inactive.");

        var utcNow = deactivatedAtUtc.ToUniversalTime();
        Status = TenantRoleStatus.Inactive;
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new TenantRoleDeactivated(Id, TenantId, actor, utcNow));
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc, ActorReference actor)
    {
        EnsureCanModifyTenantRole(actor, Origin, TenantId);

        if (Status == TenantRoleStatus.Active)
            throw new DomainRuleViolationException($"Tenant role '{Code}' is already active.");

        var utcNow = reactivatedAtUtc.ToUniversalTime();
        Status = TenantRoleStatus.Active;
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new TenantRoleReactivated(Id, TenantId, actor, utcNow));
    }

    public bool HasPermission(TenantPermissionId permissionId) =>
        _permissions.Any(p => p.PermissionId == permissionId);

    private static TenantRole CreateInternal(
        TenantRoleId id,
        Guid? tenantId,
        TenantRoleCode code,
        string name,
        string description,
        TenantRoleOrigin origin,
        DateTimeOffset createdAtUtc,
        ActorReference createdBy)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Tenant role ID cannot be empty.", nameof(id));
        ArgumentNullException.ThrowIfNull(code);

        var normalizedName = NormalizeRequired(name, "Role name", 150);
        var normalizedDescription = NormalizeRequired(description, "Role description", 500);
        var utcNow = createdAtUtc.ToUniversalTime();

        var role = new TenantRole(id, tenantId, code, normalizedName, normalizedDescription, origin);
        role.SetCreatedAudit(utcNow, createdBy);
        role.RaiseDomainEvent(new TenantRoleCreated(id, tenantId, code, origin, createdBy, utcNow));

        return role;
    }

    private static void EnsureCanModifyTenantRole(ActorReference actor, TenantRoleOrigin origin, Guid? owningTenantId)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.IdentityContext == IdentityContext.Academy)
            throw new DomainRuleViolationException("Academy-context actors cannot modify Tenant roles.");

        if (origin == TenantRoleOrigin.SystemDefined && actor.IdentityContext != IdentityContext.Platform)
            throw new DomainRuleViolationException("System-defined Tenant roles cannot be modified by Tenant administrators.");

        if (origin == TenantRoleOrigin.TenantDefined &&
            actor.IdentityContext == IdentityContext.Tenant &&
            actor.ContextId != owningTenantId)
        {
            throw new DomainRuleViolationException("A Tenant actor cannot modify roles belonging to another Tenant.");
        }
    }

    private static string NormalizeRequired(string value, string fieldName, int maxLength)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new DomainRuleViolationException($"{fieldName} cannot exceed {maxLength} characters.");
        return trimmed;
    }
}
