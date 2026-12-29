using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Academy.Accounts;
using Cohesio.IAM.Application.Academy.Accounts.Activate;
using Cohesio.IAM.Application.Academy.Accounts.Create;
using Cohesio.IAM.Application.Academy.Accounts.Deactivate;
using Cohesio.IAM.Application.Academy.Accounts.GetById;
using Cohesio.IAM.Application.Academy.Accounts.Reactivate;
using Cohesio.IAM.Application.Academy.Accounts.Suspend;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Academy;

/// <summary>Defines HTTP Minimal API endpoints for Academy-local Account management under <c>/api/v1/academy/iam</c>.</summary>
public static class AcademyAccountEndpoints
{
    /// <summary>Maps Academy account creation, lookup, activation, suspension, reactivation, and deactivation endpoints.</summary>
    public static RouteGroupBuilder MapAcademyAccountEndpoints(this RouteGroupBuilder academyGroup)
    {
        var group = academyGroup.MapGroup("/academies/{academyId:guid}/accounts").WithTags("Academy IAM - Accounts");

        group.MapPost("/", async (
            Guid academyId,
            [FromBody] CreateAcademyAccountCommand command,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var scopedCommand = command with { AcademyId = academyId };
            var result = await sender.Send(scopedCommand, cancellationToken);
            return result.ToCreatedOrProblem(id => $"/api/v1/academy/iam/academies/{academyId}/accounts/{id}");
        }).WithName("CreateAcademyAccount");

        group.MapGet("/{accountId:guid}", async (
            Guid academyId,
            Guid accountId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetAcademyAccountByIdQuery(academyId, accountId), cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("GetAcademyAccountById");

        group.MapPost("/{accountId:guid}/activate", async (
            Guid academyId,
            Guid accountId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ActivateAcademyAccountCommand(academyId, accountId), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("ActivateAcademyAccount");

        group.MapPost("/{accountId:guid}/suspend", async (
            Guid academyId,
            Guid accountId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new SuspendAcademyAccountCommand(academyId, accountId), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("SuspendAcademyAccount");

        group.MapPost("/{accountId:guid}/reactivate", async (
            Guid academyId,
            Guid accountId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ReactivateAcademyAccountCommand(academyId, accountId), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("ReactivateAcademyAccount");

        group.MapPost("/{accountId:guid}/deactivate", async (
            Guid academyId,
            Guid accountId,
            ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new DeactivateAcademyAccountCommand(academyId, accountId), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("DeactivateAcademyAccount");

        return group;
    }
}
