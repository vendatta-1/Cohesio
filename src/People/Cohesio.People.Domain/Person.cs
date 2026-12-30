using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.People.Domain;

/// <summary>Academy-local aggregate root representing one human individual (ADR-0008).</summary>
public sealed class Person : AuditableGuidEntity
{
    private Person() : base(Guid.Empty)
    {
        FirstName = string.Empty;
        LastName = string.Empty;
        Email = string.Empty;
    }

    private Person(Guid id, Guid academyId, string firstName, string lastName, string email, string? phone, string? avatarUrl) : base(id)
    {
        AcademyId = academyId;
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        Phone = phone;
        AvatarUrl = avatarUrl;
        Status = PersonStatus.Active;
        ConcurrencyVersion = 1;
    }

    public Guid AcademyId { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public string Email { get; private set; }
    public string? Phone { get; private set; }
    public string? AvatarUrl { get; private set; }
    public PersonStatus Status { get; private set; }
    public long ConcurrencyVersion { get; private set; }

    /// <summary>Creates a new active <see cref="Person"/> scoped to <paramref name="academyId"/>.</summary>
    public static Person Create(Guid id, Guid academyId, string firstName, string lastName, string email, string? phone, string? avatarUrl, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (id == Guid.Empty || academyId == Guid.Empty)
            throw new DomainRuleViolationException("PersonId and AcademyId are required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        var person = new Person(id, academyId, firstName.Trim(), lastName.Trim(), email.Trim().ToLowerInvariant(), string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(), string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl.Trim());
        person.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return person;
    }

    /// <summary>Updates personal details without altering Academy ownership.</summary>
    public void UpdateDetails(string firstName, string lastName, string email, string? phone, string? avatarUrl, DateTimeOffset nowUtc, ActorReference actor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = email.Trim().ToLowerInvariant();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl.Trim();
        ConcurrencyVersion++;
        SetModifiedAudit(nowUtc.ToUniversalTime(), actor);
    }
}
