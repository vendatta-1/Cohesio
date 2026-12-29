using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Platform.Permissions;

/// <summary>
/// Represents an explicitly defined platform authorization capability.
/// </summary>
public sealed class PlatformPermission : AggregateRoot<PlatformPermissionId>
{
    private PlatformPermission() : base(default)
    {
        Code = null!;
        Name = string.Empty;
        Description = string.Empty;
        Resource = string.Empty;
    }

    private PlatformPermission(
        PlatformPermissionId id,
        PlatformPermissionCode code,
        string name,
        string description,
        string resource,
        PlatformPermissionRiskLevel riskLevel)
        : base(id)
    {
        Code = code;
        Name = name;
        Description = description;
        Resource = resource;
        RiskLevel = riskLevel;
        Status = PlatformPermissionStatus.Active;
    }

    public PlatformPermissionCode Code { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public string Resource { get; private set; }
    public PlatformPermissionRiskLevel RiskLevel { get; private set; }
    public PlatformPermissionStatus Status { get; private set; }

    public bool IsActive => Status == PlatformPermissionStatus.Active;

    public static PlatformPermission Create(
        PlatformPermissionId id,
        PlatformPermissionCode code,
        string name,
        string description,
        string resource,
        PlatformPermissionRiskLevel riskLevel,
        DateTimeOffset createdAtUtc,
        ActorReference createdBy)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Platform permission ID cannot be empty.", nameof(id));
        ArgumentNullException.ThrowIfNull(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(resource);
        if (!Enum.IsDefined(riskLevel))
            throw new DomainRuleViolationException("Invalid permission risk level.");
        EnsurePlatformActor(createdBy);

        var permission = new PlatformPermission(
            id,
            code,
            name.Trim(),
            description.Trim(),
            resource.Trim().ToLowerInvariant(),
            riskLevel);

        permission.SetCreatedAudit(createdAtUtc.ToUniversalTime(), createdBy);
        return permission;
    }

    public void Deprecate(DateTimeOffset deprecatedAtUtc, ActorReference actor)
    {
        EnsurePlatformActor(actor);

        if (Status == PlatformPermissionStatus.Deprecated)
            throw new DomainRuleViolationException("Platform permission is already deprecated.");

        Status = PlatformPermissionStatus.Deprecated;
        SetModifiedAudit(deprecatedAtUtc.ToUniversalTime(), actor);
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc, ActorReference actor)
    {
        EnsurePlatformActor(actor);

        if (Status == PlatformPermissionStatus.Active)
            throw new DomainRuleViolationException("Platform permission is already active.");

        Status = PlatformPermissionStatus.Active;
        SetModifiedAudit(reactivatedAtUtc.ToUniversalTime(), actor);
    }

    private static void EnsurePlatformActor(ActorReference actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.IdentityContext != IdentityContext.Platform)
            throw new DomainRuleViolationException("Platform IAM operations require a Platform-context actor.");
    }
}
