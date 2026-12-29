using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Validates <see cref="RefreshTenantSessionCommand"/> inputs.
/// </summary>
public sealed class RefreshTenantSessionCommandValidator : AbstractValidator<RefreshTenantSessionCommand>
{
    /// <summary>Initializes validation rules for Tenant session refresh.</summary>
    public RefreshTenantSessionCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(512);
    }
}
