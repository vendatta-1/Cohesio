using System;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Presentation.Academy;
using Cohesio.IAM.Presentation.Platform;
using Cohesio.IAM.Presentation.Tenant;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation;

/// <summary>
/// Module composition entry point exposing all Platform IAM, Tenant IAM, and Academy IAM HTTP endpoint groups
/// (both authentication endpoints and context-protected administrative endpoints) to the Cohesio API Host
/// (ADR-0001 / ADR-0023).
/// </summary>
public static class IamEndpointRouteBuilderExtensions
{
    /// <summary>
    /// Maps all IAM HTTP endpoints under their respective API versioned prefixes, applying strict
    /// identity-context authentication policies to all protected administration groups.
    /// </summary>
    public static IEndpointRouteBuilder MapIamEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var platformGroup = endpoints.MapGroup("/api/platform/v1")
            .AddEndpointFilter<RequestLoggingEndpointFilter>();
        platformGroup.MapPlatformAuthEndpoints();

        var platformProtected = platformGroup.MapGroup(string.Empty)
            .RequireAuthorization(IamAuthorizationPolicies.PlatformAuthenticated);
        platformProtected.MapPlatformOperatorEndpoints();
        platformProtected.MapPlatformRoleEndpoints();
        platformProtected.MapPlatformRoleAssignmentEndpoints();
        platformProtected.MapPlatformDelegationEndpoints();
        platformProtected.MapPlatformAuthorizationEndpoints();
        platformProtected.MapPlatformTenantAdminEndpoints();

        var tenantGroup = endpoints.MapGroup("/api/v1/tenant-iam")
            .AddEndpointFilter<RequestLoggingEndpointFilter>()
            .AddEndpointFilter<TenantContextHeaderEndpointFilter>();
        tenantGroup.MapTenantAuthEndpoints();

        var tenantProtected = tenantGroup.MapGroup(string.Empty)
            .RequireAuthorization(IamAuthorizationPolicies.ControlPlaneAuthenticated);
        tenantProtected.MapTenantAccountEndpoints();
        tenantProtected.MapTenantMembershipEndpoints();
        tenantProtected.MapTenantRoleEndpoints();
        tenantProtected.MapTenantRoleAssignmentEndpoints();
        tenantProtected.MapTenantDelegationEndpoints();
        tenantProtected.MapTenantAuthorizationEndpoints();
        tenantProtected.MapTenantAcademyAdminEndpoints();

        var academyGroup = endpoints.MapGroup("/api/v1/academy/iam")
            .AddEndpointFilter<RequestLoggingEndpointFilter>();
        academyGroup.MapAcademyAuthEndpoints();

        var academyProtected = academyGroup.MapGroup(string.Empty)
            .RequireAuthorization(IamAuthorizationPolicies.AcademyAuthenticated);
        academyProtected.MapAcademyAccountEndpoints();
        academyProtected.MapAcademyMembershipEndpoints();
        academyProtected.MapAcademyRoleEndpoints();
        academyProtected.MapAcademyRoleAssignmentEndpoints();
        academyProtected.MapAcademyDelegationEndpoints();
        academyProtected.MapAcademyAuthorizationEndpoints();

        return endpoints;
    }
}
