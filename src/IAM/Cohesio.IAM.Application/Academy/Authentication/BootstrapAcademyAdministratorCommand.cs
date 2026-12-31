using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Tenant- or Platform-initiated command that seeds an Academy's protected <c>academy_admin</c> role
/// (if missing), provisions an Academy administrator account with active membership, assigns full Academy
/// permissions, and optionally dispatches an email-verification message.
/// </summary>
public sealed record BootstrapAcademyAdministratorCommand(
    Guid AcademyId,
    string Email,
    string DisplayName,
    string InitialPassword,
    bool ActivateImmediately = true,
    bool RequireEmailConfirmation = true) : ICommand<Guid>
{
    /// <summary>Redacts <see cref="InitialPassword"/> from logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(BootstrapAcademyAdministratorCommand)} {{ AcademyId = {AcademyId}, Email = {Email}, DisplayName = {DisplayName}, InitialPassword = [REDACTED], ActivateImmediately = {ActivateImmediately}, RequireEmailConfirmation = {RequireEmailConfirmation} }}";
}
