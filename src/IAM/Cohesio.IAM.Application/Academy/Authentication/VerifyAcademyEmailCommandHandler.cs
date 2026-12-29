using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="VerifyAcademyEmailCommand"/> via <see cref="IAcademyAuthenticationService"/>.
/// </summary>
public sealed class VerifyAcademyEmailCommandHandler(
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<VerifyAcademyEmailCommand>
{
    /// <summary>Verifies the supplied email confirmation token and activates a pending Academy account.</summary>
    public Task<Result> Handle(
        VerifyAcademyEmailCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.VerifyEmailAsync(
            request.AcademyId,
            request.Email,
            request.Token,
            cancellationToken);
    }
}
