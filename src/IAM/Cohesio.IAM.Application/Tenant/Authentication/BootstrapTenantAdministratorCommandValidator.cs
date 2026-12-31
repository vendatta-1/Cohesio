using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>Validates <see cref="BootstrapTenantAdministratorCommand"/> inputs.</summary>
public sealed class BootstrapTenantAdministratorCommandValidator
    : AbstractValidator<BootstrapTenantAdministratorCommand>
{
    /// <summary>Initializes validation rules for bootstrapping a Tenant administrator.</summary>
    public BootstrapTenantAdministratorCommandValidator()
    {
        RuleFor(x => x.TenantId).NotEmpty();
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InitialPassword).NotEmpty().MinimumLength(10).MaximumLength(128);
    }
}
