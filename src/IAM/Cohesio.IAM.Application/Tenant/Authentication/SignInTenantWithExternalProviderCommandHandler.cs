using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="SignInTenantWithExternalProviderCommand"/> using immutable external subject matching.
/// </summary>
public sealed class SignInTenantWithExternalProviderCommandHandler(
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<SignInTenantWithExternalProviderCommand, AuthSignInOutcomeDto>
{
    /// <summary>Authenticates a Tenant account via an already-linked external provider identity.</summary>
    public Task<Result<AuthSignInOutcomeDto>> Handle(
        SignInTenantWithExternalProviderCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.SignInWithExternalProviderAsync(
            request.Claims,
            request.RequestedTenantId,
            request.UserAgent,
            request.IpAddress,
            cancellationToken);
    }
}
