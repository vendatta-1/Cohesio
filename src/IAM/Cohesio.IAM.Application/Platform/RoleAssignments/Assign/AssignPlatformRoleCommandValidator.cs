using Cohesio.IAM.Domain.Platform.Scopes;
using FluentValidation;

namespace Cohesio.IAM.Application.Platform.RoleAssignments.Assign;

public sealed class AssignPlatformRoleCommandValidator : AbstractValidator<AssignPlatformRoleCommand>
{
    public AssignPlatformRoleCommandValidator()
    {
        RuleFor(x => x.TargetOperatorId).NotEmpty();
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.ScopeType).IsInEnum();
        RuleFor(x => x.ScopeId)
            .Null()
            .When(x => x.ScopeType == PlatformScopeType.Platform)
            .WithMessage("Platform scope must not specify a ScopeId.");
        RuleFor(x => x.ScopeId)
            .NotEmpty()
            .When(x => x.ScopeType != PlatformScopeType.Platform)
            .WithMessage("Non-platform scopes require a non-empty ScopeId.");
    }
}
