using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>Validates <see cref="ProvisionTenantAccountCommand"/> inputs.</summary>
public sealed class ProvisionTenantAccountCommandValidator : AbstractValidator<ProvisionTenantAccountCommand>
{
    /// <summary>Initializes validation rules for Tenant Account provisioning.</summary>
    public ProvisionTenantAccountCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InitialPassword).NotEmpty().MinimumLength(10).MaximumLength(256);
    }
}
