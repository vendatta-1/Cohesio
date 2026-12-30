using System;

namespace Cohesio.Api.Development;

/// <summary>
/// Configuration options controlling opt-in local development IAM bootstrap seeding.
/// Always disabled outside the <c>Development</c> environment regardless of configuration values.
/// </summary>
public sealed class DevelopmentSeedOptions
{
    /// <summary>Configuration section path.</summary>
    public const string SectionName = "Cohesio:DevelopmentSeed";

    /// <summary>Gets or sets whether pending EF Core migrations auto-apply on Development startup.</summary>
    public bool AutoMigrate { get; set; }

    /// <summary>Gets or sets whether local development IAM seeding executes on startup.</summary>
    public bool Enabled { get; set; }

    /// <summary>Gets or sets the deterministic local development Tenant identifier.</summary>
    public Guid DefaultTenantId { get; set; } = Guid.Parse("11111111-1111-1111-1111-111111111111");

    /// <summary>Gets or sets the deterministic local development Academy identifier.</summary>
    public Guid DefaultAcademyId { get; set; } = Guid.Parse("22222222-2222-2222-2222-222222222222");

    /// <summary>Gets or sets the starter Platform Super Admin email address.</summary>
    public string PlatformAdminEmail { get; set; } = "platform.admin@cohesio.local";

    /// <summary>Gets or sets the starter Platform Super Admin password (Development only).</summary>
    public string PlatformAdminPassword { get; set; } = "DevPlatform!2026";

    /// <summary>Gets or sets the starter Tenant Admin email address.</summary>
    public string TenantAdminEmail { get; set; } = "tenant.admin@cohesio.local";

    /// <summary>Gets or sets the starter Tenant Admin password (Development only).</summary>
    public string TenantAdminPassword { get; set; } = "DevTenant!2026";

    /// <summary>Gets or sets the starter Academy Admin email address.</summary>
    public string AcademyAdminEmail { get; set; } = "academy.admin@cohesio.local";

    /// <summary>Gets or sets the starter Academy Admin password (Development only).</summary>
    public string AcademyAdminPassword { get; set; } = "DevAcademy!2026";
}
