using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Validates <see cref="ConfirmTenantMfaEnrollmentCommand"/>.
/// </summary>
public sealed class ConfirmTenantMfaEnrollmentCommandValidator : AbstractValidator<ConfirmTenantMfaEnrollmentCommand>
{
    /// <summary>Initializes validation rules for Tenant MFA enrollment confirmation.</summary>
    public ConfirmTenantMfaEnrollmentCommandValidator()
    {
        RuleFor(x => x.VerificationCode).NotEmpty().MaximumLength(32);
    }
}
