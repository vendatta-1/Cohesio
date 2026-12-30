using System;
using Cohesio.BuildingBlocks.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace Cohesio.IAM.Infrastructure.Authorization;

/// <summary>
/// ASP.NET Core <see cref="IAuthorizationRequirement"/> specifying a required Cohesio catalog permission code
/// within a concrete <see cref="Cohesio.BuildingBlocks.Domain.Enums.IdentityContext"/>.
/// </summary>
public sealed class IamPermissionRequirement : IAuthorizationRequirement
{
    /// <summary>Creates a new permission authorization requirement.</summary>
    public IamPermissionRequirement(IdentityContext identityContext, string permissionCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(permissionCode);
        IdentityContext = identityContext;
        PermissionCode = permissionCode.Trim();
    }

    /// <summary>Target IAM identity context governing this permission check.</summary>
    public IdentityContext IdentityContext { get; }

    /// <summary>Catalog permission code required (for example, <c>platform.operators.suspend</c>).</summary>
    public string PermissionCode { get; }
}
