using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Roles.Create;

/// <summary>Validates input fields for <see cref="CreateAcademyRoleCommand"/>.</summary>
public sealed class CreateAcademyRoleCommandValidator : AbstractValidator<CreateAcademyRoleCommand>
{
    /// <summary>Configures required Academy ID, role code, name, and description validation rules.</summary>
    public CreateAcademyRoleCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
    }
}
