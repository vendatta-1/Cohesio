using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Validates <see cref="SignInTenantAccountCommand"/> inputs.
/// </summary>
public sealed class SignInTenantAccountCommandValidator : AbstractValidator<SignInTenantAccountCommand>
{
    /// <summary>Initializes validation rules for Tenant account sign-in.</summary>
    public SignInTenantAccountCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(256);
    }
}
