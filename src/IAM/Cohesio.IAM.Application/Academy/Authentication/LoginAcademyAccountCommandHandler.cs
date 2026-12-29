using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="LoginAcademyAccountCommand"/> via <see cref="IAcademyAuthenticationService"/>.
/// </summary>
public sealed class LoginAcademyAccountCommandHandler(
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<LoginAcademyAccountCommand, AuthSignInOutcomeDto>
{
    /// <summary>Executes Academy-local primary login.</summary>
    public Task<Result<AuthSignInOutcomeDto>> Handle(
        LoginAcademyAccountCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.LoginAsync(
            request.AcademyId,
            request.Identifier,
            request.Password,
            request.UserAgent,
            request.IpAddress,
            cancellationToken);
    }
}
