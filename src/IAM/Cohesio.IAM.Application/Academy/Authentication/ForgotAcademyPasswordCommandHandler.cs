using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="ForgotAcademyPasswordCommand"/> with anti-enumeration semantics.
/// </summary>
public sealed class ForgotAcademyPasswordCommandHandler(
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<ForgotAcademyPasswordCommand>
{
    /// <summary>Initiates Academy password recovery.</summary>
    public Task<Result> Handle(
        ForgotAcademyPasswordCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.ForgotPasswordAsync(
            request.AcademyId,
            request.Email,
            cancellationToken);
    }
}
