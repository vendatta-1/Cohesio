using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Tenancy.Domain;

/// <summary>Control Plane metadata identifying an Academy's isolated PostgreSQL database (ADR-0013).</summary>
public sealed class AcademyDatabaseRegistration : AuditableGuidEntity
{
    private AcademyDatabaseRegistration() : base(Guid.Empty)
    {
        DatabaseIdentifier = string.Empty;
        Provider = string.Empty;
        ConnectionKey = string.Empty;
    }

    private AcademyDatabaseRegistration(Guid id, Guid academyId, string databaseIdentifier, string provider, string connectionKey) : base(id)
    {
        AcademyId = academyId;
        DatabaseIdentifier = databaseIdentifier;
        Provider = provider;
        ConnectionKey = connectionKey;
        ProvisioningStatus = DatabaseProvisioningStatus.Ready;
    }

    public Guid AcademyId { get; private set; }
    public string DatabaseIdentifier { get; private set; }
    public string Provider { get; private set; }
    public string ConnectionKey { get; private set; }
    public DatabaseProvisioningStatus ProvisioningStatus { get; private set; }
    public DateTimeOffset? ProvisionedAtUtc { get; private set; }

    /// <summary>Creates a new Academy database registration metadata record.</summary>
    public static AcademyDatabaseRegistration Create(Guid id, Guid academyId, string databaseIdentifier, string connectionKey, DateTimeOffset nowUtc, ActorReference actor, string provider = "PostgreSQL")
    {
        if (id == Guid.Empty || academyId == Guid.Empty)
            throw new DomainRuleViolationException("RegistrationId and AcademyId are required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(databaseIdentifier);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionKey);

        var utc = nowUtc.ToUniversalTime();
        var reg = new AcademyDatabaseRegistration(id, academyId, databaseIdentifier.Trim(), provider.Trim(), connectionKey.Trim())
        {
            ProvisionedAtUtc = utc
        };
        reg.SetCreatedAudit(utc, actor);
        return reg;
    }
}
