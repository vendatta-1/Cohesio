using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Validates <see cref="VerifyAcademyEmailCommand"/> inputs.
/// </summary>
public sealed class VerifyAcademyEmailCommandValidator : AbstractValidator<VerifyAcademyEmailCommand>
{
    /// <summary>Initializes validation rules for Academy email verification.</summary>
    public VerifyAcademyEmailCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Token).NotEmpty().MaximumLength(1024);
    }
}
