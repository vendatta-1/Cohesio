using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Validates <see cref="RefreshAcademySessionCommand"/> inputs.
/// </summary>
public sealed class RefreshAcademySessionCommandValidator : AbstractValidator<RefreshAcademySessionCommand>
{
    /// <summary>Initializes validation rules for Academy session refresh.</summary>
    public RefreshAcademySessionCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(512);
    }
}
