using Cohesio.IAM.Application.Authentication;
using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>Validates <see cref="LinkTenantVerifiedExternalProviderCommand"/> inputs per external provider.</summary>
public sealed class LinkTenantVerifiedExternalProviderCommandValidator
    : AbstractValidator<LinkTenantVerifiedExternalProviderCommand>
{
    /// <summary>Initializes provider-specific token/code rules.</summary>
    public LinkTenantVerifiedExternalProviderCommandValidator()
    {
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
