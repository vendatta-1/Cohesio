using System;

namespace Cohesio.Tenancy.Application.Domains;

/// <summary>Public Academy discovery result resolved by hostname for React frontends.</summary>
public sealed record ResolvedAcademyDto(Guid AcademyId, Guid TenantId, string Name, string DisplayName, string Hostname);
