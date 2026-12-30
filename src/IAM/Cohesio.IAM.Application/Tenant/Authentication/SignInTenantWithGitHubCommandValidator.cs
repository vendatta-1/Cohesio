using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>Validates <see cref="SignInTenantWithGitHubCommand"/> inputs.</summary>
public sealed class SignInTenantWithGitHubCommandValidator : AbstractValidator<SignInTenantWithGitHubCommand>
{
    /// <summary>Initializes validation rules for GitHub OAuth code exchange.</summary>
    public SignInTenantWithGitHubCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(512);
        RuleFor(x => x.RedirectUri).NotEmpty().MaximumLength(1024);
        RuleFor(x => x.State).NotEmpty().MaximumLength(256);
    }
}
