using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Validates <see cref="DisableTenantMfaCommand"/> inputs.
/// </summary>
public sealed class DisableTenantMfaCommandValidator : AbstractValidator<DisableTenantMfaCommand>
{
    /// <summary>Initializes validation rules for disabling Tenant MFA.</summary>
    public DisableTenantMfaCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(256);
        RuleFor(x => x.VerificationCode).NotEmpty().MaximumLength(64);
    }
}
