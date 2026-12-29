using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Command to reset an Academy account's password using a short-lived, single-use opaque reset token.
/// Both <see cref="Token"/> and <see cref="NewPassword"/> are redacted from <see cref="ToString"/> output.
/// </summary>
/// <param name="AcademyId">Trusted Academy context identifier.</param>
/// <param name="Token">Single-use opaque password reset token dispatched out-of-band.</param>
/// <param name="NewPassword">Replacement password.</param>
public sealed record ResetAcademyPasswordCommand(
    Guid AcademyId,
    string Token,
    string NewPassword) : ICommand
{
    /// <summary>Returns a redacted representation safe for structured logs and exception diagnostics.</summary>
    public override string ToString() =>
        $"{nameof(ResetAcademyPasswordCommand)} {{ AcademyId = {AcademyId}, Token = [REDACTED], NewPassword = [REDACTED] }}";
}
