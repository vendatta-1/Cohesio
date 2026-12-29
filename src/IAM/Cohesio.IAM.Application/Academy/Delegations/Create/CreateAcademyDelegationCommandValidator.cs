using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Delegations.Create;

/// <summary>Validates input parameters for <see cref="CreateAcademyDelegationCommand"/>.</summary>
public sealed class CreateAcademyDelegationCommandValidator : AbstractValidator<CreateAcademyDelegationCommand>
{
    /// <summary>Ensures Academy, delegator, delegate, role, and scope identifiers are non-empty.</summary>
    public CreateAcademyDelegationCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.DelegatorMembershipId).NotEmpty();
        RuleFor(x => x.DelegateMembershipId).NotEmpty();
        RuleFor(x => x.AllowedRoleId).NotEmpty();
        RuleFor(x => x.ScopeType).IsInEnum();
        RuleFor(x => x.ScopeId).NotEmpty();
    }
}
