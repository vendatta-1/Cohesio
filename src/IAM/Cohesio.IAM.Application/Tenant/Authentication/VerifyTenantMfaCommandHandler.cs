using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="VerifyTenantMfaCommand"/> to complete a pending Tenant MFA challenge.
/// </summary>
public sealed class VerifyTenantMfaCommandHandler(
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<VerifyTenantMfaCommand, AuthSignInOutcomeDto>
{
    /// <summary>Completes Tenant MFA verification and issues an authenticated session.</summary>
    public Task<Result<AuthSignInOutcomeDto>> Handle(
        VerifyTenantMfaCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.VerifyMfaAsync(
            request.ChallengeId,
            request.Code,
            request.IsRecoveryCode,
            request.RequestedTenantId,
            request.UserAgent,
            request.IpAddress,
            cancellationToken);
    }
}
