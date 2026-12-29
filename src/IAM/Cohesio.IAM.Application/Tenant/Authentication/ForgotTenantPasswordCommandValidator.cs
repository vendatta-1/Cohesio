using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Validates <see cref="ForgotTenantPasswordCommand"/> email syntax.
/// </summary>
public sealed class ForgotTenantPasswordCommandValidator : AbstractValidator<ForgotTenantPasswordCommand>
{
    /// <summary>Initializes validation rules for Tenant password recovery.</summary>
    public ForgotTenantPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
    }
}
