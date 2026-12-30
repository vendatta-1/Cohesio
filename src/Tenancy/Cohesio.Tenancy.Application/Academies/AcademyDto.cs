using System;
using Cohesio.Tenancy.Domain;

namespace Cohesio.Tenancy.Application.Academies;

/// <summary>Read model representing an <see cref="Academy"/>.</summary>
public sealed record AcademyDto(Guid Id, Guid TenantId, string Name, string DisplayName, AcademyStatus Status, DateTimeOffset CreatedAtUtc)
{
    public static AcademyDto FromEntity(Academy a) => new(a.Id, a.TenantId, a.Name, a.DisplayName, a.Status, a.CreatedAtUtc);
}
