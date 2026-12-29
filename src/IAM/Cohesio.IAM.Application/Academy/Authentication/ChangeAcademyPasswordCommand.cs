using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Command allowing an authenticated Academy account to change its password after verifying current credentials.
/// Both password fields are redacted from <see cref="ToString"/> output.
/// </summary>
public sealed record ChangeAcademyPasswordCommand(
    Guid AcademyId,
    string CurrentPassword,
    string NewPassword) : ICommand
{
    /// <summary>Returns a redacted representation safe for logs and diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(ChangeAcademyPasswordCommand)} {{ AcademyId = {AcademyId}, CurrentPassword = [REDACTED], NewPassword = [REDACTED] }}";
}
