using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Authorization;
using Cohesio.IAM.Application.Platform.Authorization;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Authorization;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Scopes;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Platform.Scopes;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Scopes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Cohesio.IAM.Infrastructure.Authorization;

/// <summary>
/// Server-side fail-closed <see cref="IAuthorizationHandler"/> evaluating <see cref="IamPermissionRequirement"/>
/// directly against <see cref="IPlatformAuthorizationService"/>, <see cref="ITenantAuthorizationService"/>,
/// or <see cref="IAcademyAuthorizationService"/> rather than trusting static JWT role claims.
/// </summary>
public sealed class IamPermissionAuthorizationHandler(
    IHttpContextAccessor httpContextAccessor) : AuthorizationHandler<IamPermissionRequirement>
{
    /// <inheritdoc />
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        IamPermissionRequirement requirement)
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is null)
            return;

        var services = httpContext.RequestServices;
        var currentActor = services.GetService<ICurrentActor>();
        var actor = currentActor?.Actor;
        if (actor is null)
            return;

        var cancellationToken = httpContext.RequestAborted;

        switch (requirement.IdentityContext)
        {
            case IdentityContext.Platform:
                if (await EvaluatePlatformAsync(services, actor.ActorId, actor.IdentityContext, requirement.PermissionCode, cancellationToken))
                    context.Succeed(requirement);
                break;

            case IdentityContext.Tenant:
                if (await EvaluateTenantAsync(services, httpContext, actor.ActorId, actor.IdentityContext, actor.ContextId, requirement.PermissionCode, cancellationToken))
                    context.Succeed(requirement);
                break;

            case IdentityContext.Academy:
                if (await EvaluateAcademyAsync(services, httpContext, actor.ActorId, actor.IdentityContext, actor.ContextId, requirement.PermissionCode, cancellationToken))
                    context.Succeed(requirement);
                break;
        }
    }

    private static async Task<bool> EvaluatePlatformAsync(
        IServiceProvider services,
        Guid actorId,
        IdentityContext actorContext,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        if (actorContext != IdentityContext.Platform)
            return false;

        var authz = services.GetRequiredService<IPlatformAuthorizationService>();
        var decision = await authz.AuthorizeAsync(
            new PlatformAuthorizationRequest(
                new PlatformOperatorId(actorId),
                permissionCode,
                PlatformScope.Platform(),
                AllowPlatformWideInheritance: true),
            cancellationToken);

        return decision.IsAllowed;
    }

    private static async Task<bool> EvaluateTenantAsync(
        IServiceProvider services,
        HttpContext httpContext,
        Guid actorId,
        IdentityContext actorContext,
        Guid? actorContextId,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        if (actorContext == IdentityContext.Platform)
        {
            var platformAuthz = services.GetRequiredService<IPlatformAuthorizationService>();
            var platformDecision = await platformAuthz.AuthorizeAsync(
                new PlatformAuthorizationRequest(
                    new PlatformOperatorId(actorId),
                    PlatformPermissionCatalog.TenantsManage,
                    PlatformScope.Platform(),
                    AllowPlatformWideInheritance: true),
                cancellationToken);
            return platformDecision.IsAllowed;
        }

        if (actorContext != IdentityContext.Tenant || !actorContextId.HasValue || actorContextId.Value == Guid.Empty)
            return false;

        var tenantId = actorContextId.Value;
        var membershipRepo = services.GetRequiredService<ITenantMembershipRepository>();
        var membership = await membershipRepo.GetActiveOrPendingAsync(new TenantAccountId(actorId), tenantId, cancellationToken);
        if (membership is null)
            return false;

        var tenantAuthz = services.GetRequiredService<ITenantAuthorizationService>();
        var decision = await tenantAuthz.AuthorizeAsync(
            new TenantAuthorizationRequest(
                new TenantAccountId(actorId),
                membership.Id,
                tenantId,
                permissionCode,
                TenantScope.ForTenant(tenantId),
                AllowTenantWideInheritance: true),
            cancellationToken);

        return decision.IsAllowed;
    }

    private static async Task<bool> EvaluateAcademyAsync(
        IServiceProvider services,
        HttpContext httpContext,
        Guid actorId,
        IdentityContext actorContext,
        Guid? actorContextId,
        string permissionCode,
        CancellationToken cancellationToken)
    {
        if (actorContext != IdentityContext.Academy || !actorContextId.HasValue || actorContextId.Value == Guid.Empty)
            return false;

        if (httpContext.Request.RouteValues.TryGetValue("academyId", out var rawAcademyId) &&
            Guid.TryParse(rawAcademyId?.ToString(), out var routeAcademyId) &&
            routeAcademyId != actorContextId.Value)
        {
            return false;
        }

        var academyId = actorContextId.Value;
        var membershipRepo = services.GetRequiredService<IAcademyMembershipRepository>();
        var membership = await membershipRepo.GetByAccountIdAsync(new AcademyAccountId(actorId), cancellationToken);
        if (membership is null)
            return false;

        AcademyScope targetScope = AcademyScope.ForAcademy(academyId);
        if (httpContext.Request.Query.TryGetValue("branchId", out var rawBranch) &&
            Guid.TryParse(rawBranch.ToString(), out var branchId) &&
            branchId != Guid.Empty)
        {
            targetScope = AcademyScope.ForBranch(branchId);
        }

        var academyAuthz = services.GetRequiredService<IAcademyAuthorizationService>();
        var decision = await academyAuthz.AuthorizeAsync(
            new AcademyAuthorizationRequest(
                academyId,
                new AcademyAccountId(actorId),
                membership.Id,
                permissionCode,
                targetScope,
                AllowAcademyWideInheritance: true),
            cancellationToken);

        return decision.IsAllowed;
    }
}
