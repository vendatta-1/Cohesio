using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Validates <see cref="LoginAcademyAccountCommand"/> inputs.
/// </summary>
public sealed class LoginAcademyAccountCommandValidator : AbstractValidator<LoginAcademyAccountCommand>
{
    /// <summary>Initializes validation rules for Academy login.</summary>
    public LoginAcademyAccountCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.Identifier).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(256);
    }
}
