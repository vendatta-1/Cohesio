using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="RegisterAcademyStudentCommand"/> using anti-enumeration student registration rules.
/// </summary>
public sealed class RegisterAcademyStudentCommandHandler(
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<RegisterAcademyStudentCommand, AcademyStudentRegistrationResultDto>
{
    /// <summary>Registers a student inside the current Academy.</summary>
    public Task<Result<AcademyStudentRegistrationResultDto>> Handle(
        RegisterAcademyStudentCommand request,
        CancellationToken cancellationToken)
    {
        return authenticationService.RegisterStudentAsync(
            request.AcademyId,
            request.Email,
            request.Password,
            request.DisplayName,
            cancellationToken);
    }
}
