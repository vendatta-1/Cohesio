using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Tenant.Authentication;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Tenant;

/// <summary>
/// Defines HTTP Minimal API authentication, external identity login/linking, MFA, password lifecycle,
/// current-account profile, and session management endpoints for Tenant Administration IAM
/// under <c>/api/v1/tenant-iam/auth</c>, <c>/api/v1/tenant-iam/me</c>, and <c>/api/v1/tenant-iam/sessions</c>.
/// </summary>
public static class TenantAuthEndpoints
{
    /// <summary>Maps all public and authenticated Tenant IAM authentication endpoints.</summary>
    public static RouteGroupBuilder MapTenantAuthEndpoints(this RouteGroupBuilder tenantGroup)
    {
        var authGroup = tenantGroup.MapGroup("/auth").WithTags("Tenant IAM - Authentication");

        authGroup.MapPost("/sign-in", async (
            [FromBody] SignInTenantAccountCommand command,
            HttpContext httpContext,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var enriched = command with
            {
                UserAgent = command.UserAgent ?? httpContext.Request.Headers.UserAgent.ToString(),
                IpAddress = command.IpAddress ?? httpContext.Connection.RemoteIpAddress?.ToString()
            };

            var result = await sender.Send(enriched, cancellationToken);
            return result.ToOkOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PublicAuth)
        .WithName("TenantSignIn");

        authGroup.MapPost("/external/sign-in", async (
            [FromBody] SignInTenantWithExternalProviderCommand command,
            HttpContext httpContext,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var enriched = command with
            {
                UserAgent = command.UserAgent ?? httpContext.Request.Headers.UserAgent.ToString(),
                IpAddress = command.IpAddress ?? httpContext.Connection.RemoteIpAddress?.ToString()
            };

            var result = await sender.Send(enriched, cancellationToken);
            return result.ToOkOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PublicAuth)
        .WithName("TenantExternalSignIn");

        authGroup.MapPost("/mfa/verify", async (
            [FromBody] VerifyTenantMfaCommand command,
            HttpContext httpContext,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var enriched = command with
            {
                UserAgent = command.UserAgent ?? httpContext.Request.Headers.UserAgent.ToString(),
                IpAddress = command.IpAddress ?? httpContext.Connection.RemoteIpAddress?.ToString()
            };

            var result = await sender.Send(enriched, cancellationToken);
            return result.ToOkOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PublicAuth)
        .WithName("TenantVerifyMfa");

        authGroup.MapPost("/refresh", async (
            [FromBody] RefreshTenantSessionCommand command,
            HttpContext httpContext,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var enriched = command with
            {
                UserAgent = command.UserAgent ?? httpContext.Request.Headers.UserAgent.ToString(),
                IpAddress = command.IpAddress ?? httpContext.Connection.RemoteIpAddress?.ToString()
            };

            var result = await sender.Send(enriched, cancellationToken);
            return result.ToOkOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PublicAuth)
        .WithName("TenantRefreshSession");

        authGroup.MapPost("/password/forgot", async (
            [FromBody] ForgotTenantPasswordCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PasswordRecovery)
        .WithName("TenantForgotPassword");

        authGroup.MapPost("/password/reset", async (
            [FromBody] ResetTenantPasswordCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PasswordRecovery)
        .WithName("TenantResetPassword");

        var protectedAuth = authGroup.MapGroup(string.Empty)
            .RequireAuthorization(IamAuthorizationPolicies.TenantAuthenticated);

        protectedAuth.MapPost("/sign-out", async (
            [FromBody] SignOutTenantAccountCommand? command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command ?? new SignOutTenantAccountCommand(), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("TenantSignOut");

        protectedAuth.MapGet("/me", async (
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetCurrentTenantAccountQuery(), cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("TenantGetCurrentAccountAuth");

        protectedAuth.MapPost("/external/link", async (
            [FromBody] LinkTenantExternalLoginCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("TenantLinkExternalLogin");

        protectedAuth.MapPost("/password/change", async (
            [FromBody] ChangeTenantPasswordCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("TenantChangePassword");

        protectedAuth.MapPost("/mfa/enrollment", async (
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new BeginTenantMfaEnrollmentCommand(), cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("TenantBeginMfaEnrollment");

        protectedAuth.MapPost("/mfa/enrollment/confirm", async (
            [FromBody] ConfirmTenantMfaEnrollmentCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("TenantConfirmMfaEnrollment");

        protectedAuth.MapPost("/mfa/disable", async (
            [FromBody] DisableTenantMfaCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("TenantDisableMfa");

        // Contract alias: GET /api/v1/tenant-iam/me
        tenantGroup.MapGet("/me", async (
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetCurrentTenantAccountQuery(), cancellationToken);
            return result.ToOkOrProblem();
        })
        .WithTags("Tenant IAM - Authentication")
        .RequireAuthorization(IamAuthorizationPolicies.TenantAuthenticated)
        .WithName("TenantGetCurrentAccount");

        var sessionsGroup = tenantGroup.MapGroup("/sessions")
            .WithTags("Tenant IAM - Sessions")
            .RequireAuthorization(IamAuthorizationPolicies.TenantAuthenticated);

        sessionsGroup.MapGet("/", async (
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListTenantSessionsQuery(), cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("TenantListSessions");

        sessionsGroup.MapPost("/{sessionId:guid}/revoke", async (
            Guid sessionId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new RevokeTenantSessionCommand(sessionId), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("TenantRevokeSession");

        return authGroup;
    }
}
