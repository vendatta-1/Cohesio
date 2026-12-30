using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Platform.Authentication;
using Cohesio.IAM.Presentation.Authentication;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Platform;

/// <summary>
/// Defines HTTP Minimal API authentication, MFA, password lifecycle, and session management endpoints
/// for Platform Operators under <c>/api/platform/v1/auth</c> and <c>/api/platform/v1/sessions</c>.
/// </summary>
public static class PlatformAuthEndpoints
{
    private const string RefreshCookieName = "cohesio_platform_rt";
    private const string RefreshCookiePath = "/api/platform/v1/auth/refresh";

    /// <summary>Maps all public and authenticated Platform IAM authentication endpoints.</summary>
    public static RouteGroupBuilder MapPlatformAuthEndpoints(this RouteGroupBuilder platformGroup)
    {
        var authGroup = platformGroup.MapGroup("/auth").WithTags("Platform IAM - Authentication");

        authGroup.MapPost("/sign-in", async (
            [FromBody] SignInPlatformOperatorCommand command,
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
        .WithName("PlatformSignIn");

        authGroup.MapPost("/mfa/verify", async (
            [FromBody] VerifyPlatformMfaCommand command,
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
        .WithName("PlatformVerifyMfa");

        authGroup.MapPost("/refresh", async (
            [FromBody] RefreshPlatformSessionCommand? command,
            HttpContext httpContext,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var token = RefreshTokenCookieHelper.ResolveRefreshToken(httpContext, command?.RefreshToken, RefreshCookieName);
            var enriched = new RefreshPlatformSessionCommand(
                token,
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
        .WithName("PlatformRefreshSession");

        authGroup.MapPost("/password/forgot", async (
            [FromBody] ForgotPlatformPasswordCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PasswordRecovery)
        .WithName("PlatformForgotPassword");

        authGroup.MapPost("/password/reset", async (
            [FromBody] ResetPlatformPasswordCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PasswordRecovery)
        .WithName("PlatformResetPassword");

        authGroup.MapPost("/email/verify", async (
            [FromBody] VerifyPlatformEmailCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PasswordRecovery)
        .WithName("PlatformVerifyEmail");

        authGroup.MapPost("/email/resend", async (
            [FromBody] ResendPlatformEmailVerificationCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PasswordRecovery)
        .WithName("PlatformResendEmailVerification");

        var protectedAuth = authGroup.MapGroup(string.Empty)
            .RequireAuthorization(IamAuthorizationPolicies.PlatformAuthenticated);

        protectedAuth.MapPost("/sign-out", async (
            [FromBody] SignOutPlatformOperatorCommand? command,
            HttpContext httpContext,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command ?? new SignOutPlatformOperatorCommand(), cancellationToken);
            RefreshTokenCookieHelper.ClearRefreshCookie(httpContext, RefreshCookieName, RefreshCookiePath);
            return result.ToNoContentOrProblem();
        }).WithName("PlatformSignOut");

        protectedAuth.MapGet("/me", async (
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetCurrentPlatformOperatorQuery(), cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("PlatformGetCurrentOperator");

        protectedAuth.MapPost("/password/change", async (
            [FromBody] ChangePlatformPasswordCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("PlatformChangePassword");

        protectedAuth.MapPost("/mfa/enrollment", async (
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new BeginPlatformMfaEnrollmentCommand(), cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("PlatformBeginMfaEnrollment");

        protectedAuth.MapPost("/mfa/enrollment/confirm", async (
            [FromBody] ConfirmPlatformMfaEnrollmentCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("PlatformConfirmMfaEnrollment");

        protectedAuth.MapPost("/mfa/disable", async (
            [FromBody] DisablePlatformMfaCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command, cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("PlatformDisableMfa");

        var sessionsGroup = platformGroup.MapGroup("/sessions")
            .WithTags("Platform IAM - Sessions")
            .RequireAuthorization(IamAuthorizationPolicies.PlatformAuthenticated);

        sessionsGroup.MapGet("/", async (
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListPlatformSessionsQuery(), cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("PlatformListSessions");

        sessionsGroup.MapPost("/{sessionId:guid}/revoke", async (
            Guid sessionId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new RevokePlatformSessionCommand(sessionId), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("PlatformRevokeSession");

        return authGroup;
    }
}
