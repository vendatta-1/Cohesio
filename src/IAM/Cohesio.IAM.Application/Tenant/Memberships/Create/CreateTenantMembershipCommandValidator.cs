using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Memberships.Create;

public sealed class CreateTenantMembershipCommandValidator : AbstractValidator<CreateTenantMembershipCommand>
{
    public CreateTenantMembershipCommandValidator()
    {
        RuleFor(x => x.TenantAccountId).NotEmpty();
        RuleFor(x => x.TenantId).NotEmpty();
    }
}
