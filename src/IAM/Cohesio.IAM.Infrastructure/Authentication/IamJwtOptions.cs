namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Root authentication configuration holding separate JWT issuers, audiences, and signing keys
/// for Platform IAM, Tenant Administration IAM, and Academy IAM.
/// </summary>
public sealed class IamJwtOptions
{
    /// <summary>Configuration section path used when binding from <c>IConfiguration</c>.</summary>
    public const string SectionName = "Cohesio:Iam:Authentication";

    /// <summary>JWT and session settings dedicated exclusively to Platform IAM.</summary>
    public IamContextJwtOptions Platform { get; set; } = new()
    {
        Issuer = "https://auth.cohesio.internal/platform",
        Audience = "cohesio.platform.api",
        AccessTokenLifetimeMinutes = 15,
        RefreshTokenLifetimeDays = 1,
        MfaChallengeLifetimeMinutes = 5,
        TotpIssuer = "Cohesio Platform"
    };

    /// <summary>JWT and session settings dedicated exclusively to Tenant Administration IAM.</summary>
    public IamContextJwtOptions Tenant { get; set; } = new()
    {
        Issuer = "https://auth.cohesio.internal/tenant",
        Audience = "cohesio.tenant.api",
        AccessTokenLifetimeMinutes = 15,
        RefreshTokenLifetimeDays = 7,
        MfaChallengeLifetimeMinutes = 5,
        TotpIssuer = "Cohesio Tenant"
    };

    /// <summary>JWT and session settings dedicated exclusively to Academy IAM.</summary>
    public IamContextJwtOptions Academy { get; set; } = new()
    {
        Issuer = "https://auth.cohesio.internal/academy",
        Audience = "cohesio.academy.api",
        AccessTokenLifetimeMinutes = 15,
        RefreshTokenLifetimeDays = 14,
        MfaChallengeLifetimeMinutes = 5,
        TotpIssuer = "Cohesio Academy"
    };
}
