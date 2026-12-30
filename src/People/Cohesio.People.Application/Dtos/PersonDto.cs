using System;
using Cohesio.People.Domain;

namespace Cohesio.People.Application.Dtos;

/// <summary>Read model representing an Academy-scoped <see cref="Person"/>.</summary>
public sealed record PersonDto(
    Guid Id,
    Guid AcademyId,
    string FirstName,
    string LastName,
    string Email,
    string? Phone,
    string? AvatarUrl,
    PersonStatus Status)
{
    /// <summary>Maps a domain <see cref="Person"/> entity into a <see cref="PersonDto"/>.</summary>
    public static PersonDto FromEntity(Person p) =>
        new(p.Id, p.AcademyId, p.FirstName, p.LastName, p.Email, p.Phone, p.AvatarUrl, p.Status);
}
