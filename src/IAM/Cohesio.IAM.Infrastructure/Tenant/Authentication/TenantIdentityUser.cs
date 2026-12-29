using System;
using Microsoft.AspNetCore.Identity;

namespace Cohesio.IAM.Infrastructure.Tenant.Authentication;

/// <summary>
/// Isolated ASP.NET Core Identity user entity dedicated exclusively to Tenant Administration accounts
/// inside the Control Plane <c>tenant_iam</c> schema. Never shared with Platform or Academy contexts.
/// </summary>
public sealed class TenantIdentityUser : IdentityUser<Guid>
{
    /// <summary>Optional administrator display name for administrative UI presentation.</summary>
    public string? DisplayName { get; set; }
}
