using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Validates <see cref="DisableAcademyMfaCommand"/> inputs.
/// </summary>
public sealed class DisableAcademyMfaCommandValidator : AbstractValidator<DisableAcademyMfaCommand>
{
    /// <summary>Initializes validation rules for disabling Academy MFA.</summary>
    public DisableAcademyMfaCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(256);
        RuleFor(x => x.VerificationCode).NotEmpty().MaximumLength(64);
    }
}
