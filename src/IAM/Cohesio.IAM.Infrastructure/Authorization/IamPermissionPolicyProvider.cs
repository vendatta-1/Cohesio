using System;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Cohesio.IAM.Infrastructure.Authorization;

/// <summary>
/// Dynamic <see cref="IAuthorizationPolicyProvider"/> translating permission policy names
/// (<c>Cohesio.IAM.Permission.Platform:{code}</c>, <c>Cohesio.IAM.Permission.Tenant:{code}</c>,
/// and <c>Cohesio.IAM.Permission.Academy:{code}</c>) into scheme-bound <see cref="AuthorizationPolicy"/> instances.
/// </summary>
public sealed class IamPermissionPolicyProvider(
    IOptions<AuthorizationOptions> options) : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider _fallbackProvider = new(options);

    /// <inheritdoc />
    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => _fallbackProvider.GetDefaultPolicyAsync();

    /// <inheritdoc />
    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => _fallbackProvider.GetFallbackPolicyAsync();

    /// <inheritdoc />
    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName.StartsWith(IamAuthorizationPolicies.PlatformPermissionPrefix, StringComparison.Ordinal))
        {
            var code = policyName[IamAuthorizationPolicies.PlatformPermissionPrefix.Length..];
            var policy = new AuthorizationPolicyBuilder(IamAuthenticationSchemes.PlatformBearer)
                .RequireAuthenticatedUser()
                .AddRequirements(new IamPermissionRequirement(IdentityContext.Platform, code))
                .Build();
            return Task.FromResult<AuthorizationPolicy?>(policy);
        }

        if (policyName.StartsWith(IamAuthorizationPolicies.TenantPermissionPrefix, StringComparison.Ordinal))
        {
            var code = policyName[IamAuthorizationPolicies.TenantPermissionPrefix.Length..];
            var policy = new AuthorizationPolicyBuilder(IamAuthenticationSchemes.PlatformBearer, IamAuthenticationSchemes.TenantBearer)
                .RequireAuthenticatedUser()
                .AddRequirements(new IamPermissionRequirement(IdentityContext.Tenant, code))
                .Build();
            return Task.FromResult<AuthorizationPolicy?>(policy);
        }

        if (policyName.StartsWith(IamAuthorizationPolicies.AcademyPermissionPrefix, StringComparison.Ordinal))
        {
            var code = policyName[IamAuthorizationPolicies.AcademyPermissionPrefix.Length..];
            var policy = new AuthorizationPolicyBuilder(IamAuthenticationSchemes.AcademyBearer)
                .RequireAuthenticatedUser()
                .AddRequirements(new IamPermissionRequirement(IdentityContext.Academy, code))
                .Build();
            return Task.FromResult<AuthorizationPolicy?>(policy);
        }

        return _fallbackProvider.GetPolicyAsync(policyName);
    }
}
