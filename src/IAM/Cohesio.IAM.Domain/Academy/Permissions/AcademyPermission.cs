using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Academy.Permissions;

/// <summary>
/// Represents an explicitly registered Academy capability owned by Academy IAM or an Academy business module.
/// </summary>
public sealed class AcademyPermission : AggregateRoot<AcademyPermissionId>
{
    private AcademyPermission() : base(default)
    {
        Code = null!;
        Name = string.Empty;
        Description = string.Empty;
        Module = string.Empty;
    }

    private AcademyPermission(
        AcademyPermissionId id,
        AcademyPermissionCode code,
        string name,
        string description,
        string module)
        : base(id)
    {
        Code = code;
        Name = name;
        Description = description;
        Module = module;
        Status = AcademyPermissionStatus.Active;
    }

    public AcademyPermissionCode Code { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public string Module { get; private set; }
    public AcademyPermissionStatus Status { get; private set; }

    public bool IsActive => Status == AcademyPermissionStatus.Active;

    public static AcademyPermission Create(
        AcademyPermissionId id,
        AcademyPermissionCode code,
        string name,
        string description,
        string module,
        DateTimeOffset createdAtUtc,
        ActorReference createdBy)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Academy permission ID cannot be empty.", nameof(id));
        ArgumentNullException.ThrowIfNull(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentException.ThrowIfNullOrWhiteSpace(module);
        ArgumentNullException.ThrowIfNull(createdBy);

        if (createdBy.ActorType != ActorType.System && createdBy.IdentityContext != IdentityContext.Platform)
            throw new DomainRuleViolationException("Only system/platform governance can register Academy permission definitions.");

        var permission = new AcademyPermission(
            id,
            code,
            name.Trim(),
            description.Trim(),
            module.Trim());

        permission.SetCreatedAudit(createdAtUtc.ToUniversalTime(), createdBy);
        return permission;
    }
}
