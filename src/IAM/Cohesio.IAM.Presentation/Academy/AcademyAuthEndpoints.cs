using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Academy.Authentication;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Presentation.Authentication;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;

namespace Cohesio.IAM.Presentation.Academy;

/// <summary>
/// Defines HTTP Minimal API authentication, student self-registration, email verification, external login/linking,
/// TOTP MFA, password lifecycle, and session management endpoints for Academy IAM under
/// <c>/api/v1/academy/iam/academies/{academyId}/auth</c>, <c>/registration</c>, and <c>/sessions</c>.
/// </summary>
public static class AcademyAuthEndpoints
{
    private const string RefreshCookieName = "cohesio_academy_rt";
    private const string RefreshCookiePath = "/api/v1/academy/iam";

    /// <summary>Maps all public and authenticated Academy IAM authentication endpoints.</summary>
    public static RouteGroupBuilder MapAcademyAuthEndpoints(this RouteGroupBuilder academyGroup)
    {
        var scopedRoot = academyGroup.MapGroup("/academies/{academyId:guid}");
        var authGroup = scopedRoot.MapGroup("/auth").WithTags("Academy IAM - Authentication");

        authGroup.MapPost("/login", async (
            Guid academyId,
            [FromBody] LoginAcademyAccountCommand command,
            HttpContext httpContext,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var enriched = command with
            {
                AcademyId = academyId,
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
        .WithName("AcademyLogin");

        authGroup.MapPost("/external/state", async (
            Guid academyId,
            [FromBody] CreateOAuthStateRequest request,
            [FromServices] IExternalIdentityVerifier verifier,
            CancellationToken cancellationToken) =>
        {
            var state = await verifier.CreateOAuthStateAsync(
                IdentityContext.Academy,
                request.Provider,
                contextId: academyId,
                cancellationToken);
            return TypedResults.Ok(state);
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PublicAuth)
        .WithName("AcademyCreateOAuthState");

        authGroup.MapPost("/external/google", async (
            Guid academyId,
            [FromBody] LoginAcademyWithGoogleCommand command,
            HttpContext httpContext,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var enriched = command with
            {
                AcademyId = academyId,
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
        .WithName("AcademyLoginWithGoogle");

        authGroup.MapPost("/external/github", async (
            Guid academyId,
            [FromBody] LoginAcademyWithGitHubCommand command,
            HttpContext httpContext,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var enriched = command with
            {
                AcademyId = academyId,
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
        .WithName("AcademyLoginWithGitHub");

        authGroup.MapPost("/email/verify", async (
            Guid academyId,
            [FromBody] VerifyAcademyEmailCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PasswordRecovery)
        .WithName("AcademyVerifyEmail");

        authGroup.MapPost("/email/resend", async (
            Guid academyId,
            [FromBody] ResendAcademyEmailVerificationCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PasswordRecovery)
        .WithName("AcademyResendEmailVerification");

        authGroup.MapPost("/mfa/verify", async (
            Guid academyId,
            [FromBody] VerifyAcademyMfaCommand command,
            HttpContext httpContext,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var enriched = command with
            {
                AcademyId = academyId,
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
        .WithName("AcademyVerifyMfa");

        authGroup.MapPost("/refresh", async (
            Guid academyId,
            [FromBody] RefreshAcademySessionCommand? command,
            HttpContext httpContext,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var token = RefreshTokenCookieHelper.ResolveRefreshToken(httpContext, command?.RefreshToken, RefreshCookieName);
            var enriched = new RefreshAcademySessionCommand(
                academyId,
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
        .WithName("AcademyRefreshSession");

        authGroup.MapPost("/password/recovery", async (
            Guid academyId,
            [FromBody] ForgotAcademyPasswordCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PasswordRecovery)
        .WithName("AcademyForgotPassword");

        authGroup.MapPost("/password/reset", async (
            Guid academyId,
            [FromBody] ResetAcademyPasswordCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, cancellationToken);
            return result.ToNoContentOrProblem();
        })
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PasswordRecovery)
        .WithName("AcademyResetPassword");

        scopedRoot.MapPost("/registration/students", async (
            Guid academyId,
            [FromBody] RegisterAcademyStudentCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, cancellationToken);
            return result.ToOkOrProblem();
        })
        .WithTags("Academy IAM - Registration")
        .AllowAnonymous()
        .RequireRateLimiting(IamRateLimitPolicies.PasswordRecovery)
        .WithName("AcademyRegisterStudent");

        var protectedAuth = authGroup.MapGroup(string.Empty)
            .RequireAuthorization(IamAuthorizationPolicies.AcademyAuthenticated);

        protectedAuth.MapPost("/logout", async (
            Guid academyId,
            [FromBody] LogoutAcademyAccountCommand? command,
            HttpContext httpContext,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var resolved = command is null
                ? new LogoutAcademyAccountCommand(academyId)
                : command with { AcademyId = academyId };

            var result = await sender.Send(resolved, cancellationToken);
            RefreshTokenCookieHelper.ClearRefreshCookie(httpContext, RefreshCookieName, RefreshCookiePath);
            return result.ToNoContentOrProblem();
        }).WithName("AcademyLogout");

        protectedAuth.MapGet("/me", async (
            Guid academyId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetCurrentAcademyAccountQuery(academyId), cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("AcademyGetCurrentAccount");

        protectedAuth.MapPost("/external/link", async (
            Guid academyId,
            [FromBody] LinkAcademyVerifiedExternalProviderCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("AcademyLinkExternalProvider");

        protectedAuth.MapPost("/password/change", async (
            Guid academyId,
            [FromBody] ChangeAcademyPasswordCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("AcademyChangePassword");

        protectedAuth.MapPost("/mfa/enrollment", async (
            Guid academyId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new BeginAcademyMfaEnrollmentCommand(academyId), cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("AcademyBeginMfaEnrollment");

        protectedAuth.MapPost("/mfa/enrollment/confirm", async (
            Guid academyId,
            [FromBody] ConfirmAcademyMfaEnrollmentCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("AcademyConfirmMfaEnrollment");

        protectedAuth.MapPost("/mfa/disable", async (
            Guid academyId,
            [FromBody] DisableAcademyMfaCommand command,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(command with { AcademyId = academyId }, cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("AcademyDisableMfa");

        var sessionsGroup = scopedRoot.MapGroup("/sessions")
            .WithTags("Academy IAM - Sessions")
            .RequireAuthorization(IamAuthorizationPolicies.AcademyAuthenticated);

        sessionsGroup.MapGet("/", async (
            Guid academyId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListAcademySessionsQuery(academyId), cancellationToken);
            return result.ToOkOrProblem();
        }).WithName("AcademyListSessions");

        sessionsGroup.MapPost("/{sessionId:guid}/revoke", async (
            Guid academyId,
            Guid sessionId,
            [FromServices] ISender sender,
            CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new RevokeAcademySessionCommand(academyId, sessionId), cancellationToken);
            return result.ToNoContentOrProblem();
        }).WithName("AcademyRevokeSession");

        return authGroup;
    }
}
