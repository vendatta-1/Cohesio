using FluentValidation;

namespace Cohesio.Tenancy.Application.Tenants;

/// <summary>Validates <see cref="CreateTenantCommand"/>.</summary>
public sealed class CreateTenantCommandValidator : AbstractValidator<CreateTenantCommand>
{
    public CreateTenantCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.LegalName).MaximumLength(250);
    }
}
