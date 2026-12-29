using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Accounts.Create;

public sealed class CreateTenantAccountCommandValidator : AbstractValidator<CreateTenantAccountCommand>
{
    public CreateTenantAccountCommandValidator()
    {
        RuleFor(x => x.IdentityUserId).NotEmpty();
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ContactEmail).NotEmpty().EmailAddress().MaximumLength(256);
    }
}
