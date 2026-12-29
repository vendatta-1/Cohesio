using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Validates <see cref="ChangeTenantPasswordCommand"/> inputs.
/// </summary>
public sealed class ChangeTenantPasswordCommandValidator : AbstractValidator<ChangeTenantPasswordCommand>
{
    /// <summary>Initializes validation rules for Tenant password changes.</summary>
    public ChangeTenantPasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(256);
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(10).MaximumLength(256)
            .NotEqual(x => x.CurrentPassword).WithMessage("New password must differ from current password.");
    }
}
