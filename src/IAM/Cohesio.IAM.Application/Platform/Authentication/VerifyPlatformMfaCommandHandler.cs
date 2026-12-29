using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Handles <see cref="VerifyPlatformMfaCommand"/> to upgrade a pending Platform sign-in challenge into an AAL2 session.
/// </summary>
public sealed class VerifyPlatformMfaCommandHandler(
    IPlatformAuthenticationService authenticationService)
    : ICommandHandler<VerifyPlatformMfaCommand, AuthSignInOutcomeDto>
{
    /// <summary>Completes Platform MFA verification and issues an authenticated session.</summary>
    public Task<Result<AuthSignInOutcomeDto>> Handle(
        VerifyPlatformMfaCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.VerifyMfaAsync(
            request.ChallengeId,
            request.Code,
            request.IsRecoveryCode,
            request.UserAgent,
            request.IpAddress,
            cancellationToken);
    }
}
