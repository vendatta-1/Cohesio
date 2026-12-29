using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Validates <see cref="ResetAcademyPasswordCommand"/> inputs before verifying the hashed reset token.
/// </summary>
public sealed class ResetAcademyPasswordCommandValidator : AbstractValidator<ResetAcademyPasswordCommand>
{
    /// <summary>Initializes validation rules for Academy password reset.</summary>
    public ResetAcademyPasswordCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.Token).NotEmpty().MaximumLength(512);
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(8).MaximumLength(256);
    }
}
