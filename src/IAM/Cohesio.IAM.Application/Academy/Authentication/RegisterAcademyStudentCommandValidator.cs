using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Validates <see cref="RegisterAcademyStudentCommand"/> inputs.
/// </summary>
public sealed class RegisterAcademyStudentCommandValidator : AbstractValidator<RegisterAcademyStudentCommand>
{
    /// <summary>Initializes validation rules for Academy student self-registration.</summary>
    public RegisterAcademyStudentCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(256);
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
    }
}
