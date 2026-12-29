using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Validates <see cref="VerifyTenantMfaCommand"/> inputs.
/// </summary>
public sealed class VerifyTenantMfaCommandValidator : AbstractValidator<VerifyTenantMfaCommand>
{
    /// <summary>Initializes validation rules for Tenant MFA verification.</summary>
    public VerifyTenantMfaCommandValidator()
    {
        RuleFor(x => x.ChallengeId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(64);
    }
}
