using FluentValidation;

namespace Cohesio.IAM.Application.Academy.RoleAssignments.Assign;

/// <summary>Validates required identifiers and scope parameters for <see cref="AssignAcademyRoleCommand"/>.</summary>
public sealed class AssignAcademyRoleCommandValidator : AbstractValidator<AssignAcademyRoleCommand>
{
    /// <summary>Configures validation rules ensuring Academy, Membership, Role, and Scope targets are non-empty.</summary>
    public AssignAcademyRoleCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.MembershipId).NotEmpty();
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.ScopeType).IsInEnum();
        RuleFor(x => x.ScopeId).NotEmpty();
    }
}
