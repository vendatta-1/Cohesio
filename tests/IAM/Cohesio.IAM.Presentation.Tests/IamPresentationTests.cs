using System;
using System.Linq;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Presentation.Results;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Platform.Errors;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Cohesio.IAM.Presentation;
using Cohesio.IAM.Presentation.Authentication;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Cohesio.IAM.Presentation.Tests;

/// <summary>
/// Verifies centralized Result-to-HTTP mapping, complete IAM endpoint registration (management + authentication),
/// and strict per-context authorization policy metadata across Platform IAM, Tenant IAM, and Academy IAM.
/// </summary>
public sealed class IamPresentationTests
{
    [Fact]
    public void ResultHttpMapper_maps_error_types_to_expected_http_status_codes()
    {
        var notFound = Result.Failure(PlatformIamErrors.OperatorNotFound(System.Guid.NewGuid())).ToNoContentOrProblem();
        var forbidden = Result.Failure(PlatformIamErrors.InvalidActorContext()).ToNoContentOrProblem();
        var unauthorized = Result.Failure(PlatformIamErrors.ActorRequired()).ToNoContentOrProblem();
        var conflict = Result.Failure(PlatformIamErrors.RoleCodeAlreadyExists("admin")).ToNoContentOrProblem();
        var ok = Result.Success("payload").ToOkOrProblem();
        var noContent = Result.Success().ToNoContentOrProblem();

        Assert.Equal(StatusCodes.Status404NotFound, Assert.IsType<ProblemHttpResult>(notFound).StatusCode);
        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ProblemHttpResult>(forbidden).StatusCode);
        Assert.Equal(StatusCodes.Status401Unauthorized, Assert.IsType<ProblemHttpResult>(unauthorized).StatusCode);
        Assert.Equal(StatusCodes.Status409Conflict, Assert.IsType<ProblemHttpResult>(conflict).StatusCode);
        Assert.IsType<Ok<string>>(ok);
        Assert.IsType<NoContent>(noContent);
    }

    [Fact]
    public void MapIamEndpoints_registers_platform_tenant_and_academy_management_and_auth_routes_with_policies()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Host.UseDefaultServiceProvider(options =>
        {
            options.ValidateScopes = true;
            options.ValidateOnBuild = true;
        });
        builder.Services.AddSingleton<ISender, NoOpSender>();
        using var app = builder.Build();

        app.MapIamEndpoints();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(ds => ds.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();

        var routePatterns = endpoints
            .Select(e => e.RoutePattern.RawText ?? string.Empty)
            .ToList();

        // Management routes
        Assert.Contains(routePatterns, r => r.StartsWith("/api/platform/v1/operators"));
        Assert.Contains(routePatterns, r => r.StartsWith("/api/platform/v1/roles"));
        Assert.Contains(routePatterns, r => r.StartsWith("/api/platform/v1/role-assignments"));
        Assert.Contains(routePatterns, r => r.StartsWith("/api/platform/v1/delegations"));
        Assert.Contains(routePatterns, r => r.StartsWith("/api/platform/v1/authorization/evaluate"));

        Assert.Contains(routePatterns, r => r.StartsWith("/api/v1/tenant-iam/accounts"));
        Assert.Contains(routePatterns, r => r.StartsWith("/api/v1/tenant-iam/memberships"));
        Assert.Contains(routePatterns, r => r.StartsWith("/api/v1/tenant-iam/roles"));
        Assert.Contains(routePatterns, r => r.StartsWith("/api/v1/tenant-iam/role-assignments"));
        Assert.Contains(routePatterns, r => r.StartsWith("/api/v1/tenant-iam/delegations"));
        Assert.Contains(routePatterns, r => r.StartsWith("/api/v1/tenant-iam/authorization/evaluate"));

        Assert.Contains(routePatterns, r => r.StartsWith("/api/v1/academy/iam/academies/{academyId:guid}/accounts"));
        Assert.Contains(routePatterns, r => r.StartsWith("/api/v1/academy/iam/academies/{academyId:guid}/memberships"));
        Assert.Contains(routePatterns, r => r.StartsWith("/api/v1/academy/iam/academies/{academyId:guid}/roles"));
        Assert.Contains(routePatterns, r => r.StartsWith("/api/v1/academy/iam/academies/{academyId:guid}/role-assignments"));
        Assert.Contains(routePatterns, r => r.StartsWith("/api/v1/academy/iam/academies/{academyId:guid}/delegations"));
        Assert.Contains(routePatterns, r => r.StartsWith("/api/v1/academy/iam/academies/{academyId:guid}/authorization/evaluate"));

        // Provisioning routes
        Assert.Contains(routePatterns, r => r == "/api/platform/v1/operators/provision");
        Assert.Contains(routePatterns, r => r == "/api/v1/tenant-iam/accounts/provision");
        Assert.Contains(routePatterns, r => r == "/api/v1/academy/iam/academies/{academyId:guid}/accounts/provision");

        // Unsafe unverified raw external-claims endpoints must NOT be publicly exposed
        Assert.DoesNotContain(routePatterns, r => r == "/api/v1/tenant-iam/auth/external/sign-in");
        Assert.DoesNotContain(routePatterns, r => r == "/api/v1/academy/iam/academies/{academyId:guid}/auth/external/login");

        // Verified Pass 2 Google OIDC & GitHub OAuth endpoints ARE exposed
        Assert.Contains(routePatterns, r => r == "/api/v1/tenant-iam/auth/external/state");
        Assert.Contains(routePatterns, r => r == "/api/v1/tenant-iam/auth/external/google");
        Assert.Contains(routePatterns, r => r == "/api/v1/tenant-iam/auth/external/github");
        Assert.Contains(routePatterns, r => r == "/api/v1/tenant-iam/auth/external/link");

        Assert.Contains(routePatterns, r => r == "/api/v1/academy/iam/academies/{academyId:guid}/auth/external/state");
        Assert.Contains(routePatterns, r => r == "/api/v1/academy/iam/academies/{academyId:guid}/auth/external/google");
        Assert.Contains(routePatterns, r => r == "/api/v1/academy/iam/academies/{academyId:guid}/auth/external/github");
        Assert.Contains(routePatterns, r => r == "/api/v1/academy/iam/academies/{academyId:guid}/auth/external/link");

        // Authentication routes
        Assert.Contains(routePatterns, r => r == "/api/platform/v1/auth/sign-in");
        Assert.Contains(routePatterns, r => r == "/api/platform/v1/auth/mfa/verify");
        Assert.Contains(routePatterns, r => r == "/api/platform/v1/auth/refresh");
        Assert.Contains(routePatterns, r => r == "/api/platform/v1/auth/me");
        Assert.Contains(routePatterns, r => r == "/api/platform/v1/sessions/");

        Assert.Contains(routePatterns, r => r == "/api/v1/tenant-iam/auth/sign-in");
        Assert.Contains(routePatterns, r => r == "/api/v1/tenant-iam/auth/me");
        Assert.Contains(routePatterns, r => r == "/api/v1/tenant-iam/me");
        Assert.Contains(routePatterns, r => r == "/api/v1/tenant-iam/sessions/");

        Assert.Contains(routePatterns, r => r == "/api/v1/academy/iam/academies/{academyId:guid}/auth/login");
        Assert.Contains(routePatterns, r => r == "/api/v1/academy/iam/academies/{academyId:guid}/registration/students");
        Assert.Contains(routePatterns, r => r == "/api/v1/academy/iam/academies/{academyId:guid}/auth/email/verify");
        Assert.Contains(routePatterns, r => r == "/api/v1/academy/iam/academies/{academyId:guid}/auth/me");
        Assert.Contains(routePatterns, r => r == "/api/v1/academy/iam/academies/{academyId:guid}/sessions/");

        // Verify public endpoints explicitly allow anonymous access and declare rate limiting policies
        var platformSignIn = endpoints.Single(e => e.RoutePattern.RawText == "/api/platform/v1/auth/sign-in");
        Assert.NotNull(platformSignIn.Metadata.GetMetadata<IAllowAnonymous>());
        Assert.Equal(IamRateLimitPolicies.PublicAuth, platformSignIn.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName);

        var platformReset = endpoints.Single(e => e.RoutePattern.RawText == "/api/platform/v1/auth/password/reset");
        Assert.NotNull(platformReset.Metadata.GetMetadata<IAllowAnonymous>());
        Assert.Equal(IamRateLimitPolicies.PasswordRecovery, platformReset.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName);

        var academyRegister = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/academy/iam/academies/{academyId:guid}/registration/students");
        Assert.NotNull(academyRegister.Metadata.GetMetadata<IAllowAnonymous>());
        Assert.Equal(IamRateLimitPolicies.PasswordRecovery, academyRegister.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName);

        // Verify protected endpoints enforce strict context-specific policies
        var platformMe = endpoints.Single(e => e.RoutePattern.RawText == "/api/platform/v1/auth/me");
        Assert.Contains(
            platformMe.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.PlatformAuthenticated);

        var tenantMe = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/tenant-iam/auth/me");
        Assert.Contains(
            tenantMe.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.TenantAuthenticated);

        var tenantAccounts = endpoints.First(e => e.RoutePattern.RawText == "/api/v1/tenant-iam/accounts/");
        Assert.Contains(
            tenantAccounts.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.ControlPlaneAuthenticated);

        var academyMe = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/academy/iam/academies/{academyId:guid}/auth/me");
        Assert.Contains(
            academyMe.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.AcademyAuthenticated);

        // Verify declarative server-side catalog permission policies on management endpoints
        var provisionOperator = endpoints.Single(e => e.RoutePattern.RawText == "/api/platform/v1/operators/provision");
        Assert.Contains(
            provisionOperator.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.PlatformPermission(PlatformPermissionCatalog.OperatorsCreate));

        var provisionTenantAccount = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/tenant-iam/accounts/provision");
        Assert.Contains(
            provisionTenantAccount.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.TenantPermission(TenantPermissionCatalog.MembersInvite));

        var provisionAcademyAccount = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/academy/iam/academies/{academyId:guid}/accounts/provision");
        Assert.Contains(
            provisionAcademyAccount.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.AcademyPermission(AcademyPermissionCatalog.AccountsUpdate));

        // Verify Tenant & Academy Administrator bootstrap endpoints and policies
        var listAcademyAdmins = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/tenant-iam/academies/{academyId:guid}/administrators/" && e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.Contains("GET") == true);
        Assert.Contains(
            listAcademyAdmins.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.TenantPermission(TenantPermissionCatalog.AcademiesAdministratorsRead));

        var bootstrapAcademyAdmin = endpoints.Single(e => e.RoutePattern.RawText == "/api/v1/tenant-iam/academies/{academyId:guid}/administrators/" && e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.Contains("POST") == true);
        Assert.Contains(
            bootstrapAcademyAdmin.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.TenantPermission(TenantPermissionCatalog.AcademiesAdministratorsInvite));

        var listTenantAdmins = endpoints.Single(e => e.RoutePattern.RawText == "/api/platform/v1/tenants/{tenantId:guid}/administrators/" && e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.Contains("GET") == true);
        Assert.Contains(
            listTenantAdmins.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.PlatformPermission(PlatformPermissionCatalog.TenantsView));

        var bootstrapTenantAdmin = endpoints.Single(e => e.RoutePattern.RawText == "/api/platform/v1/tenants/{tenantId:guid}/administrators/" && e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.Contains("POST") == true);
        Assert.Contains(
            bootstrapTenantAdmin.Metadata.GetOrderedMetadata<IAuthorizeData>(),
            a => a.Policy == IamAuthorizationPolicies.PlatformPermission(PlatformPermissionCatalog.TenantsManage));
    }

    [Fact]
    public void RefreshTokenCookieHelper_writes_httponly_samesite_strict_cookie_and_redacts_body()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[RefreshTokenCookieHelper.TransportHeader] = "cookie";
        context.Request.Scheme = "https";

        var tokens = new AuthTokenPairDto(
            AccessToken: "jwt-access",
            AccessTokenExpiresAtUtc: DateTimeOffset.UtcNow.AddMinutes(15),
            RefreshToken: "raw-refresh-secret",
            RefreshTokenExpiresAtUtc: DateTimeOffset.UtcNow.AddDays(1),
            SessionId: Guid.NewGuid());

        var outcome = new AuthSignInOutcomeDto(
            AuthStatus.Authenticated,
            AuthAssuranceLevel.Aal1,
            DateTimeOffset.UtcNow,
            tokens,
            MfaChallengeId: null,
            AvailableMfaMethods: Array.Empty<string>(),
            ActorId: Guid.NewGuid(),
            ContextId: null);

        var sanitized = RefreshTokenCookieHelper.ApplyIfCookieRequested(
            context,
            outcome,
            "cohesio_platform_rt",
            "/api/platform/v1/auth");

        Assert.Equal(string.Empty, sanitized.Tokens!.RefreshToken);
        var setCookie = context.Response.Headers.SetCookie.ToString();
        Assert.Contains("cohesio_platform_rt=raw-refresh-secret", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/platform/v1/auth", setCookie, StringComparison.OrdinalIgnoreCase);
    }
}
