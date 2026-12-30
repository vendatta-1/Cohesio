using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>Validates <see cref="SignInTenantWithGoogleCommand"/> inputs.</summary>
public sealed class SignInTenantWithGoogleCommandValidator : AbstractValidator<SignInTenantWithGoogleCommand>
{
    /// <summary>Initializes validation rules requiring a non-empty Google ID token.</summary>
    public SignInTenantWithGoogleCommandValidator()
    {
        RuleFor(x => x.IdToken).NotEmpty().MaximumLength(8192);
    }
}
