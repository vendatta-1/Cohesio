using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Authenticated Academy admin command to atomically provision an Academy-local account (staff, instructor, or student)
/// with isolated ASP.NET Core Identity credentials (<c>AcademyIdentityUser</c>), <c>AcademyAccount</c>,
/// and <c>AcademyMembership</c>.
/// The initial password is redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record ProvisionAcademyAccountCommand(
    Guid AcademyId,
    string Email,
    string DisplayName,
    string InitialPassword,
    bool ActivateImmediately = true,
    bool RequireEmailConfirmation = true) : ICommand<Guid>
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(ProvisionAcademyAccountCommand)} {{ AcademyId = {AcademyId}, Email = {Email}, DisplayName = {DisplayName}, InitialPassword = [REDACTED], ActivateImmediately = {ActivateImmediately}, RequireEmailConfirmation = {RequireEmailConfirmation} }}";
}
