using FluentValidation;

namespace Cohesio.IAM.Application.Platform.Operators.Create;

public sealed class CreatePlatformOperatorCommandValidator : AbstractValidator<CreatePlatformOperatorCommand>
{
    public CreatePlatformOperatorCommandValidator()
    {
        RuleFor(x => x.IdentityUserId).NotEmpty();
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
    }
}
