using FluentValidation;

namespace Cohesio.IAM.Application.Tenant.RoleAssignments.Assign;

public sealed class AssignTenantRoleCommandValidator : AbstractValidator<AssignTenantRoleCommand>
{
    public AssignTenantRoleCommandValidator()
    {
        RuleFor(x => x.MembershipId).NotEmpty();
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.ScopeType).IsInEnum();
        RuleFor(x => x.ScopeId).NotEmpty();
    }
}
