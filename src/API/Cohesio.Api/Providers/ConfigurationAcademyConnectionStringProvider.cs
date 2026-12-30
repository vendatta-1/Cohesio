using System;
using Cohesio.BuildingBlocks.Application.Abstractions.Tenancy;
using Cohesio.IAM.Infrastructure.Academy.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace Cohesio.Api.Providers;

/// <summary>
/// Resolves the active Academy PostgreSQL connection string for the current request using either
/// an Academy-specific connection entry (<c>AcademyDatabases:{academyId}</c>) or the local development
/// fallback (<c>ConnectionStrings:AcademyDefault</c>).
/// </summary>
public sealed class ConfigurationAcademyConnectionStringProvider(
    IConfiguration configuration,
    IHttpContextAccessor httpContextAccessor)
    : IAcademyConnectionStringProvider, IAcademyDatabaseResolver
{
    /// <inheritdoc />
    public string GetRequiredConnectionString() => GetRequiredConnectionString(academyId: null);

    /// <inheritdoc />
    public string GetRequiredConnectionString(Guid? academyId)
    {
        var resolvedId = academyId?.ToString()
            ?? httpContextAccessor.HttpContext?.Request.RouteValues["academyId"]?.ToString();

        if (!string.IsNullOrWhiteSpace(resolvedId))
        {
            var dedicated = configuration[$"AcademyDatabases:{resolvedId}"];
            if (!string.IsNullOrWhiteSpace(dedicated))
                return dedicated;
        }

        var fallback = configuration.GetConnectionString("AcademyDefault");
        if (string.IsNullOrWhiteSpace(fallback))
        {
            throw new InvalidOperationException(
                "No Academy database connection string is configured. Set 'ConnectionStrings:AcademyDefault' or 'AcademyDatabases:{academyId}'.");
        }

        return fallback;
    }
}
