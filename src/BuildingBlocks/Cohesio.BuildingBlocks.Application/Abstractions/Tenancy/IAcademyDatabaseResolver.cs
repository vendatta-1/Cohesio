using System;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Tenancy;

/// <summary>
/// Resolves the PostgreSQL connection string for an isolated Academy Data Plane database
/// (ADR-0013), used by Academy-scoped modules (IAM, People, Catalog, Offerings, Learning).
/// </summary>
public interface IAcademyDatabaseResolver
{
    /// <summary>Returns the connection string for the active request's Academy database or configured fallback.</summary>
    string GetRequiredConnectionString(Guid? academyId = null);
}
