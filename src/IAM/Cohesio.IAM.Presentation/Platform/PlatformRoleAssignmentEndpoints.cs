using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Platform.RoleAssignments;
using Cohesio.IAM.Application.Platform.RoleAssignments.Activate;
using Cohesio.IAM.Application.Platform.RoleAssignments.Assign;
using Cohesio.IAM.Application.Platform.RoleAssignments.ListByOperator;
using Cohesio.IAM.Application.Platform.RoleAssignments.Reactivate;
using Cohesio.IAM.Application.Platform.RoleAssignments.Revoke;
using Cohesio.IAM.Application.Platform.RoleAssignments.Suspend;
using Cohesio.IAM.Presentation.Shared;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Platform;

/// <summary>
/// Defines HTTP Minimal API endpoints for scoped Platform Role Assignment administration under <c>/api/platform/v1</c>.
/// </summary>
public static class PlatformRoleAssignmentEndpoints
{
    /// <summary>Maps role assignment creation, operator assignment listing, and lifecycle action endpoints.</summary>
    public static RouteGroupBuilder MapPlatformRoleAssignmentEndpoints(this RouteGroupBuilder platformGroup)
    {
        var group = platformGroup.MapGroup("/role-assignments").WithTags("Platform IAM - Role Assignments");

        group.MapPost("/", async (
            [FromBody] AssignPlatformRoleCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/platform/v1/role-assignments/{id}");
        }).WithName("AssignPlatformRole");

        platformGroup.MapGet("/operators/{operatorId:guid}/role-assignments", async (
            Guid operatorId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListOperatorRoleAssignmentsQuery(operatorId), cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("ListPlatformOperatorRoleAssignments").WithTags("Platform IAM - Role Assignments");

        group.MapPost("/{assignmentId:guid}/activate", async (
            Guid assignmentId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ActivatePlatformRoleAssignmentCommand(assignmentId), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("ActivatePlatformRoleAssignment");

        group.MapPost("/{assignmentId:guid}/suspend", async (
            Guid assignmentId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new SuspendPlatformRoleAssignmentCommand(assignmentId), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("SuspendPlatformRoleAssignment");

        group.MapPost("/{assignmentId:guid}/reactivate", async (
            Guid assignmentId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ReactivatePlatformRoleAssignmentCommand(assignmentId), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("ReactivatePlatformRoleAssignment");

        group.MapPost("/{assignmentId:guid}/revoke", async (
            Guid assignmentId,
            [FromBody] RevokeReasonRequest? request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new RevokePlatformRoleAssignmentCommand(assignmentId, Reason: request?.Reason),
                cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("RevokePlatformRoleAssignment");

        return group;
    }
}
