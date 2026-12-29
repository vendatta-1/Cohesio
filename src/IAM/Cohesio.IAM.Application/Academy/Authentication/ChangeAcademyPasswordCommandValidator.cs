using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Validates <see cref="ChangeAcademyPasswordCommand"/> inputs.
/// </summary>
public sealed class ChangeAcademyPasswordCommandValidator : AbstractValidator<ChangeAcademyPasswordCommand>
{
    /// <summary>Initializes validation rules for Academy password changes.</summary>
    public ChangeAcademyPasswordCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(256);
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8).MaximumLength(256)
            .NotEqual(x => x.CurrentPassword).WithMessage("New password must differ from current password.");
    }
}
