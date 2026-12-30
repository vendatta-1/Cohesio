using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>Validates <see cref="LoginAcademyWithGitHubCommand"/> inputs.</summary>
public sealed class LoginAcademyWithGitHubCommandValidator : AbstractValidator<LoginAcademyWithGitHubCommand>
{
    /// <summary>Initializes validation rules for Academy GitHub OAuth code exchange.</summary>
    public LoginAcademyWithGitHubCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(512);
        RuleFor(x => x.RedirectUri).NotEmpty().MaximumLength(1024);
        RuleFor(x => x.State).NotEmpty().MaximumLength(256);
    }
}
