using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="VerifyAcademyMfaCommand"/> to complete a pending Academy MFA challenge.
/// </summary>
public sealed class VerifyAcademyMfaCommandHandler(
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<VerifyAcademyMfaCommand, AuthSignInOutcomeDto>
{
    /// <summary>Completes Academy MFA verification and issues an Academy-scoped session.</summary>
    public Task<Result<AuthSignInOutcomeDto>> Handle(
        VerifyAcademyMfaCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.VerifyMfaAsync(
            request.AcademyId,
            request.ChallengeId,
            request.Code,
            request.IsRecoveryCode,
            request.UserAgent,
            request.IpAddress,
            cancellationToken);
    }
}
