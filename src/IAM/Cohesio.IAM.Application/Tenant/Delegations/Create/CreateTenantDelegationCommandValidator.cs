using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.Delegations.Create;

public sealed class CreateTenantDelegationCommandValidator : AbstractValidator<CreateTenantDelegationCommand>
{
    public CreateTenantDelegationCommandValidator()
    {
        RuleFor(x => x.TenantId).NotEmpty();
        RuleFor(x => x.GrantingMembershipId).NotEmpty();
        RuleFor(x => x.DelegateMembershipId).NotEmpty();
        RuleFor(x => x.AllowedRoleId).NotEmpty();
        RuleFor(x => x.ScopeType).IsInEnum();
        RuleFor(x => x.ScopeId).NotEmpty();
    }
}
