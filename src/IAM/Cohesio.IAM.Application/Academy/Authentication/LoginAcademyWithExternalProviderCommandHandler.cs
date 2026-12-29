using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="LoginAcademyWithExternalProviderCommand"/> using immutable external subject matching.
/// </summary>
public sealed class LoginAcademyWithExternalProviderCommandHandler(
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<LoginAcademyWithExternalProviderCommand, AuthSignInOutcomeDto>
{
    /// <summary>Authenticates an Academy account via a linked external provider.</summary>
    public Task<Result<AuthSignInOutcomeDto>> Handle(
        LoginAcademyWithExternalProviderCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.LoginWithExternalProviderAsync(
            request.AcademyId,
            request.Claims,
            request.UserAgent,
            request.IpAddress,
            cancellationToken);
    }
}
