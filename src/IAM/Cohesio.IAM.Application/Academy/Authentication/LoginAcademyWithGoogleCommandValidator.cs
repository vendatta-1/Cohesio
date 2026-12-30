using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>Validates <see cref="LoginAcademyWithGoogleCommand"/> inputs.</summary>
public sealed class LoginAcademyWithGoogleCommandValidator : AbstractValidator<LoginAcademyWithGoogleCommand>
{
    /// <summary>Initializes validation rules requiring a valid Academy ID and Google ID token.</summary>
    public LoginAcademyWithGoogleCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.IdToken).NotEmpty().MaximumLength(8192);
    }
}
