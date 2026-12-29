using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Tenant.Permissions;

/// <summary>
/// Represents an explicitly defined Tenant administrative capability in the platform-governed catalog.
/// </summary>
public sealed class TenantPermission : AggregateRoot<TenantPermissionId>
{
    private TenantPermission() : base(default)
    {
        Code = null!;
        Name = string.Empty;
        Description = string.Empty;
        Category = string.Empty;
    }

    private TenantPermission(
        TenantPermissionId id,
        TenantPermissionCode code,
        string name,
        string description,
        string category)
        : base(id)
    {
        Code = code;
        Name = name;
        Description = description;
        Category = category;
        Status = TenantPermissionStatus.Active;
    }

    public TenantPermissionCode Code { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public string Category { get; private set; }
    public TenantPermissionStatus Status { get; private set; }

    public bool IsActive => Status == TenantPermissionStatus.Active;

    public static TenantPermission Create(
        TenantPermissionId id,
        TenantPermissionCode code,
        string name,
        string description,
        string category,
        DateTimeOffset createdAtUtc,
        ActorReference createdBy)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Tenant permission ID cannot be empty.", nameof(id));
        ArgumentNullException.ThrowIfNull(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        EnsurePlatformActor(createdBy);

        var permission = new TenantPermission(
            id,
            code,
            name.Trim(),
            description.Trim(),
            category.Trim().ToLowerInvariant());

        permission.SetCreatedAudit(createdAtUtc.ToUniversalTime(), createdBy);
        return permission;
    }

    public void Deactivate(DateTimeOffset deactivatedAtUtc, ActorReference actor)
    {
        EnsurePlatformActor(actor);

        if (Status == TenantPermissionStatus.Inactive)
            throw new DomainRuleViolationException("Tenant permission is already inactive.");

        Status = TenantPermissionStatus.Inactive;
        SetModifiedAudit(deactivatedAtUtc.ToUniversalTime(), actor);
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc, ActorReference actor)
    {
        EnsurePlatformActor(actor);

        if (Status == TenantPermissionStatus.Active)
            throw new DomainRuleViolationException("Tenant permission is already active.");

        Status = TenantPermissionStatus.Active;
        SetModifiedAudit(reactivatedAtUtc.ToUniversalTime(), actor);
    }

    private static void EnsurePlatformActor(ActorReference actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.IdentityContext != IdentityContext.Platform)
            throw new DomainRuleViolationException("Only Platform governance actors can manage the Tenant permission catalog.");
    }
}
