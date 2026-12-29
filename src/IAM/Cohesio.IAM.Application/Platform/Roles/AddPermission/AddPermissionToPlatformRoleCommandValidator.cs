using FluentValidation;

namespace Cohesio.IAM.Application.Platform.Roles.AddPermission;

public sealed class AddPermissionToPlatformRoleCommandValidator : AbstractValidator<AddPermissionToPlatformRoleCommand>
{
    public AddPermissionToPlatformRoleCommandValidator()
    {
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.PermissionCode).NotEmpty().MaximumLength(150);
    }
}
