using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Validates <see cref="VerifyAcademyMfaCommand"/> inputs.
/// </summary>
public sealed class VerifyAcademyMfaCommandValidator : AbstractValidator<VerifyAcademyMfaCommand>
{
    /// <summary>Initializes validation rules for Academy MFA verification.</summary>
    public VerifyAcademyMfaCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.ChallengeId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(64);
    }
}
