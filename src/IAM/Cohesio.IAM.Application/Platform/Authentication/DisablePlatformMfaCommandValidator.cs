using FluentValidation;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Validates <see cref="DisablePlatformMfaCommand"/> inputs.
/// </summary>
public sealed class DisablePlatformMfaCommandValidator : AbstractValidator<DisablePlatformMfaCommand>
{
    /// <summary>Initializes validation rules for disabling Platform MFA.</summary>
    public DisablePlatformMfaCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(256);
        RuleFor(x => x.VerificationCode).NotEmpty().MaximumLength(64);
    }
}
