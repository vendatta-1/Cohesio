using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace Cohesio.Api.Health;

/// <summary>
/// Health check verifying live connectivity to a PostgreSQL database using <see cref="NpgsqlConnection"/>.
/// </summary>
public sealed class PostgreSqlHealthCheck(string connectionString, string databaseLabel) : IHealthCheck
{
    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1;";
            await command.ExecuteScalarAsync(cancellationToken);

            return HealthCheckResult.Healthy($"PostgreSQL '{databaseLabel}' is reachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy($"PostgreSQL '{databaseLabel}' check failed.", ex);
        }
    }
}
