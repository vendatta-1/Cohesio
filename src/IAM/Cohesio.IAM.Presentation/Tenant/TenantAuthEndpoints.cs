using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Tenant.Authentication;
using Cohesio.IAM.Presentation.Authentication;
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
    private const string RefreshCookieName = "cohesio_tenant_rt";
    private const string RefreshCookiePath = "/api/v1/tenant-iam/auth/refresh";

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
            if (result.IsSuccess)
            {
                var adjusted = RefreshTokenCookieHelper.ApplyIfCookieRequested(httpContext, result.Value, RefreshCookieName, RefreshCookiePath);
                return TypedResults.Ok(adjusted);
            }
            return result.ToOkOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PublicAuth)
        .WithName("TenantSignIn");

        authGroup.MapPost("/external/state", async (
            [FromBody] CreateOAuthStateRequest request,
            [FromServices] IExternalIdentityVerifier verifier,
            CancellationToken cancellationToken) =>
        {
            var state = await verifier.CreateOAuthStateAsync(
                IdentityContext.Tenant,
                request.Provider,
                contextId: null,
                cancellationToken);
            return TypedResults.Ok(state);
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PublicAuth)
        .WithName("TenantCreateOAuthState");

        authGroup.MapPost("/external/google", async (
            [FromBody] SignInTenantWithGoogleCommand command,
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
            if (result.IsSuccess)
            {
                var adjusted = RefreshTokenCookieHelper.ApplyIfCookieRequested(httpContext, result.Value, RefreshCookieName, RefreshCookiePath);
                return TypedResults.Ok(adjusted);
            }
            return result.ToOkOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PublicAuth)
        .WithName("TenantSignInWithGoogle");

        authGroup.MapPost("/external/github", async (
            [FromBody] SignInTenantWithGitHubCommand command,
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
            if (result.IsSuccess)
            {
                var adjusted = RefreshTokenCookieHelper.ApplyIfCookieRequested(httpContext, result.Value, RefreshCookieName, RefreshCookiePath);
                return TypedResults.Ok(adjusted);
            }
            return result.ToOkOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PublicAuth)
        .WithName("TenantSignInWithGitHub");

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
            if (result.IsSuccess)
            {
                var adjusted = RefreshTokenCookieHelper.ApplyIfCookieRequested(httpContext, result.Value, RefreshCookieName, RefreshCookiePath);
                return TypedResults.Ok(adjusted);
            }
            return result.ToOkOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PublicAuth)
        .WithName("TenantVerifyMfa");

        authGroup.MapPost("/refresh", async (
            [FromBody] RefreshTenantSessionCommand? command,
            HttpContext httpContext,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var token = RefreshTokenCookieHelper.ResolveRefreshToken(httpContext, command?.RefreshToken, RefreshCookieName);
            var enriched = new RefreshTenantSessionCommand(
                token,
                command?.RequestedTenantId,
                command?.UserAgent ?? httpContext.Request.Headers.UserAgent.ToString(),
                command?.IpAddress ?? httpContext.Connection.RemoteIpAddress?.ToString());

            var result = await sender.Send(enriched, cancellationToken);
            if (result.IsSuccess)
            {
                var adjusted = RefreshTokenCookieHelper.ApplyIfCookieRequested(httpContext, result.Value, RefreshCookieName, RefreshCookiePath);
                return TypedResults.Ok(adjusted);
            }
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

        authGroup.MapPost("/email/verify", async (
            [FromBody] VerifyTenantEmailCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PasswordRecovery)
        .WithName("TenantVerifyEmail");

        authGroup.MapPost("/email/resend", async (
            [FromBody] ResendTenantEmailVerificationCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PasswordRecovery)
        .WithName("TenantResendEmailVerification");

        var protectedAuth = authGroup.MapGroup(string.Empty)
            .RequireAuthorization(IamAuthorizationPolicies.TenantAuthenticated);

        protectedAuth.MapPost("/sign-out", async (
            [FromBody] SignOutTenantAccountCommand? command,
            HttpContext httpContext,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command ?? new SignOutTenantAccountCommand(), cancellationToken);
            RefreshTokenCookieHelper.ClearRefreshCookie(httpContext, RefreshCookieName, RefreshCookiePath);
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
            [FromBody] LinkTenantVerifiedExternalProviderCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("TenantLinkExternalProvider");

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
