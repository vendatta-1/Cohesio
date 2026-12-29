using FluentValidation;

namespace Cohesio.IAM.Application.Platform.Roles.Create;

public sealed class CreatePlatformRoleCommandValidator : AbstractValidator<CreatePlatformRoleCommand>
{
    public CreatePlatformRoleCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
    }
}
