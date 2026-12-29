using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Public self-registration command for prospective students inside an Academy.
/// Clients can never choose a role; server-side Academy policy controls initial role and verification state.
/// The plaintext password is redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record RegisterAcademyStudentCommand(
    Guid AcademyId,
    string Email,
    string Password,
    string DisplayName) : ICommand<AcademyStudentRegistrationResultDto>
{
    /// <summary>Returns a redacted representation preventing password leakage in logs.</summary>
    public override string ToString() =>
        $"{nameof(RegisterAcademyStudentCommand)} {{ AcademyId = {AcademyId}, Email = {Email}, Password = [REDACTED], DisplayName = {DisplayName} }}";
}
