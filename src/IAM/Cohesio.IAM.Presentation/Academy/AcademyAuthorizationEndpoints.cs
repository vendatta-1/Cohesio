using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Academy.Authorization;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.Scopes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Academy;

/// <summary>
/// Exposes server-side Academy IAM authorization evaluation endpoints supporting Academy, Branch, and Resource scopes
/// under <c>/api/v1/academy/iam</c>.
/// </summary>
public static class AcademyAuthorizationEndpoints
{
    /// <summary>Maps the fail-closed Academy and Branch authorization evaluation endpoint.</summary>
    public static RouteGroupBuilder MapAcademyAuthorizationEndpoints(this RouteGroupBuilder academyGroup)
    {
        var group = academyGroup.MapGroup("/academies/{academyId:guid}/authorization").WithTags("Academy IAM - Authorization");

        group.MapPost("/evaluate", async (
            Guid academyId,
            [FromBody] EvaluateAcademyAuthorizationHttpRequest request,
            [FromServices] IAcademyAuthorizationService authorizationService,
            CancellationToken cancellationToken) =>
        {
            try
            {
                var scope = AcademyScope.Create(request.ScopeType, request.ScopeId);
                var decision = await authorizationService.AuthorizeAsync(
                    new AcademyAuthorizationRequest(
                        academyId,
                        new AcademyAccountId(request.AccountId),
                        new AcademyMembershipId(request.MembershipId),
                        request.PermissionCode,
                        scope,
                        request.AllowAcademyWideInheritance),
                    cancellationToken);

                return Results.Ok(decision);
            }
            catch (DomainRuleViolationException ex)
            {
                return Results.Ok(AcademyAuthorizationDecision.Deny(ex.Message));
            }
        }).WithName("EvaluateAcademyAuthorization");

        return group;
    }
}
