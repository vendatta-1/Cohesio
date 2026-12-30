using Cohesio.IAM.Application.Authentication;
using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>Validates <see cref="LinkAcademyVerifiedExternalProviderCommand"/> inputs per external provider.</summary>
public sealed class LinkAcademyVerifiedExternalProviderCommandValidator
    : AbstractValidator<LinkAcademyVerifiedExternalProviderCommand>
{
    /// <summary>Initializes provider-specific token/code rules.</summary>
    public LinkAcademyVerifiedExternalProviderCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.Provider).IsInEnum();

        When(x => x.Provider == ExternalAuthProvider.Google, () =>
        {
            RuleFor(x => x.IdToken).NotEmpty().MaximumLength(8192);
        });

        When(x => x.Provider == ExternalAuthProvider.GitHub, () =>
        {
            RuleFor(x => x.Code).NotEmpty().MaximumLength(512);
            RuleFor(x => x.RedirectUri).NotEmpty().MaximumLength(1024);
            RuleFor(x => x.State).NotEmpty().MaximumLength(256);
        });
    }
}
