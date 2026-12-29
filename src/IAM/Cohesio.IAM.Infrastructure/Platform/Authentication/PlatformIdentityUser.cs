using System;
using Microsoft.AspNetCore.Identity;

namespace Cohesio.IAM.Infrastructure.Platform.Authentication;

/// <summary>
/// Isolated ASP.NET Core Identity user entity dedicated exclusively to Platform Operators
/// inside the Control Plane <c>platform_iam</c> schema. Never shared with Tenant or Academy contexts.
/// </summary>
public sealed class PlatformIdentityUser : IdentityUser<Guid>
{
    /// <summary>Optional operator display name for administrative UI presentation.</summary>
    public string? DisplayName { get; set; }
}
