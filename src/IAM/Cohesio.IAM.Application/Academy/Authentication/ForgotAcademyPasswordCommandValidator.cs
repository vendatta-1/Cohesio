using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Validates <see cref="ForgotAcademyPasswordCommand"/> inputs.
/// </summary>
public sealed class ForgotAcademyPasswordCommandValidator : AbstractValidator<ForgotAcademyPasswordCommand>
{
    /// <summary>Initializes validation rules for Academy password recovery.</summary>
    public ForgotAcademyPasswordCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
    }
}
