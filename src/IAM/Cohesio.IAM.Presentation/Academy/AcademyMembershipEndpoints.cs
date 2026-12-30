using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Academy.Memberships;
using Cohesio.IAM.Application.Academy.Memberships.Activate;
using Cohesio.IAM.Application.Academy.Memberships.Create;
using Cohesio.IAM.Application.Academy.Memberships.List;
using Cohesio.IAM.Application.Academy.Memberships.Revoke;
using Cohesio.IAM.Application.Academy.Memberships.Suspend;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Presentation.Authorization;
using Cohesio.IAM.Presentation.Shared;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Academy;

/// <summary>Defines HTTP Minimal API endpoints for Academy Membership management under <c>/api/v1/academy/iam</c>.</summary>
public static class AcademyMembershipEndpoints
{
    /// <summary>Maps Academy membership creation, activation, suspension, and revocation endpoints.</summary>
    public static RouteGroupBuilder MapAcademyMembershipEndpoints(this RouteGroupBuilder academyGroup)
    {
        var group = academyGroup.MapGroup("/academies/{academyId:guid}/memberships").WithTags("Academy IAM - Memberships");

        group.MapPost("/", async (
            Guid academyId,
            [FromBody] CreateAcademyMembershipCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var scopedCommand = command with { AcademyId = academyId };
            var result = await sender.Send(scopedCommand, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/iam/academies/{academyId}/memberships/{id}");
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.AccountsUpdate)
        .WithIdempotency(IdempotencyScope.Academy, "academy.memberships.create")
        .WithName("CreateAcademyMembership");

        group.MapGet("/", async (
            Guid academyId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListAcademyMembershipsQuery(academyId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.MembershipsRead)
        .WithName("ListAcademyMemberships");

        group.MapPost("/{membershipId:guid}/activate", async (
            Guid academyId,
            Guid membershipId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ActivateAcademyMembershipCommand(academyId, membershipId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.MembershipsReactivate)
        .WithName("ActivateAcademyMembership");

        group.MapPost("/{membershipId:guid}/suspend", async (
            Guid academyId,
            Guid membershipId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new SuspendAcademyMembershipCommand(academyId, membershipId), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.MembershipsSuspend)
        .WithName("SuspendAcademyMembership");

        group.MapPost("/{membershipId:guid}/revoke", async (
            Guid academyId,
            Guid membershipId,
            [FromBody] RevokeReasonRequest? request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new RevokeAcademyMembershipCommand(academyId, membershipId, request?.Reason),
                cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.MembershipsRevoke)
        .WithName("RevokeAcademyMembership");

        return group;
    }
}
