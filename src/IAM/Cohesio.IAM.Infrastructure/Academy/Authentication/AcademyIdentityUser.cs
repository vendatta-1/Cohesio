using System;
using Microsoft.AspNetCore.Identity;

namespace Cohesio.IAM.Infrastructure.Academy.Authentication;

/// <summary>
/// Isolated ASP.NET Core Identity user entity dedicated exclusively to one Academy's isolated database
/// (<c>academy_iam</c> schema, ADR-0021). Never shared with Platform, Tenant, or other Academies.
/// </summary>
public sealed class AcademyIdentityUser : IdentityUser<Guid>
{
    /// <summary>Human-readable display name captured during student registration or staff provisioning.</summary>
    public string? DisplayName { get; set; }
}
