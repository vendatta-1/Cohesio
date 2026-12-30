using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Academy.RoleAssignments;
using Cohesio.IAM.Application.Academy.RoleAssignments.Assign;
using Cohesio.IAM.Application.Academy.RoleAssignments.ListByMembership;
using Cohesio.IAM.Application.Academy.RoleAssignments.Revoke;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Presentation.Authorization;
using Cohesio.IAM.Presentation.Shared;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Academy;

/// <summary>
/// Defines HTTP Minimal API endpoints for scoped Academy Role Assignments (Academy, Branch, and Resource scopes)
/// under <c>/api/v1/academy/iam</c>.
/// </summary>
public static class AcademyRoleAssignmentEndpoints
{
    /// <summary>Maps Academy role assignment creation, listing by membership, and revocation endpoints.</summary>
    public static RouteGroupBuilder MapAcademyRoleAssignmentEndpoints(this RouteGroupBuilder academyGroup)
    {
        var group = academyGroup.MapGroup("/academies/{academyId:guid}/role-assignments").WithTags("Academy IAM - Role Assignments");

        group.MapPost("/", async (
            Guid academyId,
            [FromBody] AssignAcademyRoleCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var scopedCommand = command with { AcademyId = academyId };
            var result = await sender.Send(scopedCommand, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/iam/academies/{academyId}/role-assignments/{id}");
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.RolesAssign)
        .WithIdempotency(IdempotencyScope.Academy, "academy.role-assignments.create")
        .WithName("AssignAcademyRole");

        academyGroup.MapGet("/academies/{academyId:guid}/memberships/{membershipId:guid}/role-assignments", async (
            Guid academyId,
            Guid membershipId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListAcademyMembershipRoleAssignmentsQuery(academyId, membershipId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.RolesAssignmentsRead)
        .WithName("ListAcademyMembershipRoleAssignments").WithTags("Academy IAM - Role Assignments");

        group.MapPost("/{assignmentId:guid}/revoke", async (
            Guid academyId,
            Guid assignmentId,
            [FromBody] RevokeReasonRequest? request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(
                new RevokeAcademyRoleAssignmentCommand(academyId, assignmentId, request?.Reason),
                cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireAcademyPermission(AcademyPermissionCatalog.RolesRevoke)
        .WithName("RevokeAcademyRoleAssignment");

        return group;
    }
}
