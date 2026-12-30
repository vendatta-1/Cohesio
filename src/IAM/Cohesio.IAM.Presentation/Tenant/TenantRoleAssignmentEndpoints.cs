using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Presentation.Filters;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Tenant.RoleAssignments;
using Cohesio.IAM.Application.Tenant.RoleAssignments.Assign;
using Cohesio.IAM.Application.Tenant.RoleAssignments.ListByMembership;
using Cohesio.IAM.Application.Tenant.RoleAssignments.Revoke;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Presentation.Authorization;
using Cohesio.IAM.Presentation.Shared;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Tenant;

/// <summary>Defines HTTP Minimal API endpoints for Tenant Role Assignment management under <c>/api/v1/tenant-iam</c>.</summary>
public static class TenantRoleAssignmentEndpoints
{
    /// <summary>Maps Tenant role assignment creation, listing by membership, and revocation endpoints.</summary>
    public static RouteGroupBuilder MapTenantRoleAssignmentEndpoints(this RouteGroupBuilder tenantGroup)
    {
        var group = tenantGroup.MapGroup("/role-assignments").WithTags("Tenant IAM - Role Assignments");

        group.MapPost("/", async (
            [FromBody] AssignTenantRoleCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/v1/tenant-iam/role-assignments/{id}");
        })
        .RequireTenantPermission(TenantPermissionCatalog.RolesAssign)
        .WithIdempotency(IdempotencyScope.Tenant, "tenant.role-assignments.create")
        .WithName("AssignTenantRole");

        tenantGroup.MapGet("/memberships/{membershipId:guid}/role-assignments", async (
            Guid membershipId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListTenantMembershipRoleAssignmentsQuery(membershipId), cancellationToken);
            return result.ToOkOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.RolesRead)
        .WithName("ListTenantMembershipRoleAssignments").WithTags("Tenant IAM - Role Assignments");

        group.MapPost("/{assignmentId:guid}/revoke", async (
            Guid assignmentId,
            [FromBody] RevokeReasonRequest? request,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new RevokeTenantRoleAssignmentCommand(assignmentId, request?.Reason), cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .RequireTenantPermission(TenantPermissionCatalog.RolesRevoke)
        .WithName("RevokeTenantRoleAssignment");

        return group;
    }
}
