using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="ResetAcademyPasswordCommand"/> by verifying the hashed opaque token and revoking active sessions.
/// </summary>
public sealed class ResetAcademyPasswordCommandHandler(
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<ResetAcademyPasswordCommand>
{
    /// <summary>Resets an Academy account's password using a single-use opaque token.</summary>
    public Task<Result> Handle(
        ResetAcademyPasswordCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.ResetPasswordAsync(
            request.AcademyId,
            request.Token,
            request.NewPassword,
            cancellationToken);
    }
}
