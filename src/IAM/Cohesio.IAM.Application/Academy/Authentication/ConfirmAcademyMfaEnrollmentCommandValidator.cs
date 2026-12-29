using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Validates <see cref="ConfirmAcademyMfaEnrollmentCommand"/> inputs.
/// </summary>
public sealed class ConfirmAcademyMfaEnrollmentCommandValidator : AbstractValidator<ConfirmAcademyMfaEnrollmentCommand>
{
    /// <summary>Initializes validation rules for Academy MFA enrollment confirmation.</summary>
    public ConfirmAcademyMfaEnrollmentCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.VerificationCode).NotEmpty().MaximumLength(32);
    }
}
