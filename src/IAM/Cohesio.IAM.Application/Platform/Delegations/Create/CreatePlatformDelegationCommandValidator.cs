using FluentValidation;

namespace Cohesio.IAM.Application.Platform.Delegations.Create;

public sealed class CreatePlatformDelegationCommandValidator : AbstractValidator<CreatePlatformDelegationCommand>
{
    public CreatePlatformDelegationCommandValidator()
    {
        RuleFor(x => x.DelegatorOperatorId).NotEmpty();
        RuleFor(x => x.DelegateOperatorId).NotEmpty();
        RuleFor(x => x.AllowedRoleId).NotEmpty();
        RuleFor(x => x.ScopeType).IsInEnum();
    }
}
