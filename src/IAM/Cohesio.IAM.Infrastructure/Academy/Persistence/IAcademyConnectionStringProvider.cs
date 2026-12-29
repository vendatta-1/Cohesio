namespace Cohesio.IAM.Infrastructure.Academy.Persistence;

/// <summary>
/// Resolves the trusted PostgreSQL connection string for the currently active Academy database
/// from server-side Tenancy metadata (ADR-0012 / ADR-0013).
/// </summary>
public interface IAcademyConnectionStringProvider
{
    /// <summary>Returns the connection string for the current request's resolved Academy database.</summary>
    string GetRequiredConnectionString();
}
