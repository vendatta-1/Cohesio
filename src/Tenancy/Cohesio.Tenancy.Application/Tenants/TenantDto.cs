using System;
using Cohesio.Tenancy.Domain;

namespace Cohesio.Tenancy.Application.Tenants;

/// <summary>Read model representing a customer <see cref="Tenant"/>.</summary>
public sealed record TenantDto(Guid Id, string Name, string? LegalName, string? OrganizationType, TenantStatus Status, DateTimeOffset CreatedAtUtc)
{
    public static TenantDto FromEntity(Tenant t) => new(t.Id, t.Name, t.LegalName, t.OrganizationType, t.Status, t.CreatedAtUtc);
}
