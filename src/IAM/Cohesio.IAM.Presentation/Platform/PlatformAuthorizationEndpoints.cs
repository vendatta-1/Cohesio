using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Platform.Authorization;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Scopes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Platform;

/// <summary>
/// Exposes server-side Platform IAM authorization evaluation endpoints under <c>/api/platform/v1/authorization</c>.
/// </summary>
public static class PlatformAuthorizationEndpoints
{
    /// <summary>Maps the fail-closed Platform authorization evaluation endpoint.</summary>
    public static RouteGroupBuilder MapPlatformAuthorizationEndpoints(this RouteGroupBuilder platformGroup)
    {
        var group = platformGroup.MapGroup("/authorization").WithTags("Platform IAM - Authorization");

        group.MapPost("/evaluate", async (
            [FromBody] EvaluatePlatformAuthorizationHttpRequest request,
            [FromServices] IPlatformAuthorizationService authorizationService,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var scope = PlatformScope.Create(request.ScopeType, request.ScopeId);
                var decision = await authorizationService.AuthorizeAsync(
                    new PlatformAuthorizationRequest(
                        new PlatformOperatorId(request.OperatorId),
                        request.PermissionCode,
                        scope,
                        request.AllowPlatformWideInheritance),
                    cancellationToken);

                return Results.Ok(decision);
            }
            catch (DomainRuleViolationException ex)
            {
                return Results.Ok(PlatformAuthorizationDecision.Deny(ex.Message));
            }
        }).WithName("EvaluatePlatformAuthorization");

        return group;
    }
}
