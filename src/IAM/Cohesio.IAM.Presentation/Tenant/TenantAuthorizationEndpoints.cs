using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Tenant.Authorization;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.Scopes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Tenant;

/// <summary>Exposes server-side Tenant IAM authorization evaluation endpoints under <c>/api/v1/tenant-iam/authorization</c>.</summary>
public static class TenantAuthorizationEndpoints
{
    /// <summary>Maps the fail-closed Tenant IAM authorization evaluation endpoint.</summary>
    public static RouteGroupBuilder MapTenantAuthorizationEndpoints(this RouteGroupBuilder tenantGroup)
    {
        var group = tenantGroup.MapGroup("/authorization").WithTags("Tenant IAM - Authorization");

        group.MapPost("/evaluate", async (
            [FromBody] EvaluateTenantAuthorizationHttpRequest request,
            [FromServices] ITenantAuthorizationService authorizationService,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var scope = TenantScope.Create(request.ScopeType, request.ScopeId);
                var decision = await authorizationService.AuthorizeAsync(
                    new TenantAuthorizationRequest(
                        new TenantAccountId(request.AccountId),
                        new TenantMembershipId(request.MembershipId),
                        request.TenantId,
                        request.PermissionCode,
                        scope,
                        request.AllowTenantWideInheritance),
                    cancellationToken);

                return Results.Ok(decision);
            }
            catch (DomainRuleViolationException ex)
            {
                return Results.Ok(TenantAuthorizationDecision.Deny(ex.Message));
            }
        }).WithName("EvaluateTenantAuthorization");

        return group;
    }
}
