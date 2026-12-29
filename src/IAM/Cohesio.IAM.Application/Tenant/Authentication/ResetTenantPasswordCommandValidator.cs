using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Validates <see cref="ResetTenantPasswordCommand"/> fields before verifying the hashed reset token.
/// </summary>
public sealed class ResetTenantPasswordCommandValidator : AbstractValidator<ResetTenantPasswordCommand>
{
    /// <summary>Initializes validation rules for Tenant password reset.</summary>
    public ResetTenantPasswordCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(512);
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(10).MaximumLength(256);
    }
}
