using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Platform.Authorization;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Platform.RoleAssignments;
using Cohesio.IAM.Infrastructure.Authentication;
using Cohesio.IAM.Infrastructure.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Cohesio.IAM.Infrastructure.Tests.Authentication;

/// <summary>
/// Unit tests verifying <see cref="RedisTokenRevocationStore"/> instant JWT revocation semantics
/// and <see cref="IamPermissionPolicyProvider"/> / <see cref="IamPermissionAuthorizationHandler"/>
/// server-side fail-closed authorization evaluation.
/// </summary>
public sealed class RedisTokenRevocationAndPermissionTests
{
    [Fact]
    public async Task RedisTokenRevocationStore_revokes_individual_session_and_actor_cutoff_per_context()
    {
        var cache = new InMemoryTestCacheService();
        var store = new RedisTokenRevocationStore(cache);

        var actorId = Guid.NewGuid();
        var sessionA = Guid.NewGuid();
        var sessionB = Guid.NewGuid();
        var issuedAt = new DateTimeOffset(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);

        Assert.False(await store.IsTokenRevokedAsync(IdentityContext.Platform, sessionA, actorId, issuedAt));
        Assert.False(await store.IsTokenRevokedAsync(IdentityContext.Platform, sessionB, actorId, issuedAt));

        // Revoking sessionA invalidates only sessionA in Platform context
        await store.RevokeSessionAsync(IdentityContext.Platform, sessionA, TimeSpan.FromMinutes(15));
        Assert.True(await store.IsTokenRevokedAsync(IdentityContext.Platform, sessionA, actorId, issuedAt));
        Assert.False(await store.IsTokenRevokedAsync(IdentityContext.Platform, sessionB, actorId, issuedAt));
        Assert.False(await store.IsTokenRevokedAsync(IdentityContext.Tenant, sessionA, actorId, issuedAt));

        // Revoking all tokens for actor up to 10:05 invalidates sessionB issued at 10:00,
        // while allowing a brand-new token issued strictly after 10:05
        var cutoff = issuedAt.AddMinutes(5);
        await store.RevokeAllForActorAsync(IdentityContext.Platform, actorId, cutoff, TimeSpan.FromMinutes(15));

        Assert.True(await store.IsTokenRevokedAsync(IdentityContext.Platform, sessionB, actorId, issuedAt));
        Assert.True(await store.IsTokenRevokedAsync(IdentityContext.Platform, sessionB, actorId, cutoff));
        Assert.False(await store.IsTokenRevokedAsync(IdentityContext.Platform, sessionB, actorId, cutoff.AddSeconds(1)));
        Assert.False(await store.IsTokenRevokedAsync(IdentityContext.Academy, sessionB, actorId, issuedAt));
    }

    [Fact]
    public async Task IamPermissionPolicyProvider_builds_dynamic_policies_for_all_three_contexts()
    {
        var provider = new IamPermissionPolicyProvider(Options.Create(new AuthorizationOptions()));

        var platformPolicy = await provider.GetPolicyAsync(
            IamAuthorizationPolicies.PlatformPermission(PlatformPermissionCatalog.OperatorsCreate));
        var tenantPolicy = await provider.GetPolicyAsync(
            IamAuthorizationPolicies.TenantPermission("tenant.members.invite"));
        var academyPolicy = await provider.GetPolicyAsync(
            IamAuthorizationPolicies.AcademyPermission("iam.accounts.read"));

        Assert.NotNull(platformPolicy);
        Assert.Contains(IamAuthenticationSchemes.PlatformBearer, platformPolicy!.AuthenticationSchemes);
        var platformReq = Assert.Single(platformPolicy.Requirements.OfType<IamPermissionRequirement>());
        Assert.Equal(IdentityContext.Platform, platformReq.IdentityContext);
        Assert.Equal(PlatformPermissionCatalog.OperatorsCreate, platformReq.PermissionCode);

        Assert.NotNull(tenantPolicy);
        Assert.Contains(IamAuthenticationSchemes.TenantBearer, tenantPolicy!.AuthenticationSchemes);
        Assert.Contains(IamAuthenticationSchemes.PlatformBearer, tenantPolicy.AuthenticationSchemes);

        Assert.NotNull(academyPolicy);
        Assert.Contains(IamAuthenticationSchemes.AcademyBearer, academyPolicy!.AuthenticationSchemes);
    }

    [Fact]
    public async Task IamPermissionAuthorizationHandler_succeeds_when_allowed_and_fails_closed_when_denied()
    {
        var actorId = Guid.NewGuid();
        var allowed = await EvaluatePlatformHandlerAsync(actorId, allow: true);
        var denied = await EvaluatePlatformHandlerAsync(actorId, allow: false);

        Assert.True(allowed);
        Assert.False(denied);
    }

    private static async Task<bool> EvaluatePlatformHandlerAsync(Guid actorId, bool allow)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ICurrentActor>(new FixedCurrentActor(
            new ActorReference(actorId, ActorType.Human, IdentityContext.Platform)));
        services.AddSingleton<IPlatformAuthorizationService>(new StubPlatformAuthorizationService(allow));

        using var provider = services.BuildServiceProvider();
        var httpContext = new DefaultHttpContext { RequestServices = provider };
        var accessor = new HttpContextAccessor { HttpContext = httpContext };

        var handler = new IamPermissionAuthorizationHandler(accessor);
        var requirement = new IamPermissionRequirement(IdentityContext.Platform, PlatformPermissionCatalog.OperatorsCreate);
        var authContext = new AuthorizationHandlerContext(
            [requirement],
            new ClaimsPrincipal(new ClaimsIdentity("test")),
            resource: null);

        await handler.HandleAsync(authContext);
        return authContext.HasSucceeded;
    }

    private sealed class FixedCurrentActor(ActorReference actor) : ICurrentActor
    {
        public ActorReference? Actor => actor;
        public bool IsAuthenticated => true;
    }

    private sealed class StubPlatformAuthorizationService(bool allow) : IPlatformAuthorizationService
    {
        public Task<PlatformAuthorizationDecision> AuthorizeAsync(
            PlatformAuthorizationRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(allow
                ? PlatformAuthorizationDecision.Allow(PlatformRoleAssignmentId.New())
                : PlatformAuthorizationDecision.Deny("Denied by test stub."));
    }
}
