using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="SignInTenantAccountCommand"/> via <see cref="ITenantAuthenticationService"/>.
/// </summary>
public sealed class SignInTenantAccountCommandHandler(
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<SignInTenantAccountCommand, AuthSignInOutcomeDto>
{
    /// <summary>Executes primary Tenant account sign-in.</summary>
    public Task<Result<AuthSignInOutcomeDto>> Handle(
        SignInTenantAccountCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.SignInAsync(
            request.Email,
            request.Password,
            request.RequestedTenantId,
            request.UserAgent,
            request.IpAddress,
            cancellationToken);
    }
}
