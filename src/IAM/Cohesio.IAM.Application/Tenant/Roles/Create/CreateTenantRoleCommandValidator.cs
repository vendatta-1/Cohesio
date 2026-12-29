using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Roles.Create;

public sealed class CreateTenantRoleCommandValidator : AbstractValidator<CreateTenantRoleCommand>
{
    public CreateTenantRoleCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
    }
}
