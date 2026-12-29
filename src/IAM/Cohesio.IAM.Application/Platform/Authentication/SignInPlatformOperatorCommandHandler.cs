using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Handles <see cref="SignInPlatformOperatorCommand"/> by delegating credential verification,
/// lockout checks, domain lifecycle verification, and MFA/session issuance to <see cref="IPlatformAuthenticationService"/>.
/// </summary>
public sealed class SignInPlatformOperatorCommandHandler(
    IPlatformAuthenticationService authenticationService)
    : ICommandHandler<SignInPlatformOperatorCommand, AuthSignInOutcomeDto>
{
    /// <summary>Executes Platform Operator primary sign-in.</summary>
    public Task<Result<AuthSignInOutcomeDto>> Handle(
        SignInPlatformOperatorCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.SignInAsync(
            request.Email,
            request.Password,
            request.UserAgent,
            request.IpAddress,
            cancellationToken);
    }
}
