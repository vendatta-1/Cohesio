using FluentValidation;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Validates <see cref="ChangePlatformPasswordCommand"/> parameters.
/// </summary>
public sealed class ChangePlatformPasswordCommandValidator : AbstractValidator<ChangePlatformPasswordCommand>
{
    /// <summary>Initializes validation rules for Platform password changes.</summary>
    public ChangePlatformPasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(256);
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(12).MaximumLength(256)
            .NotEqual(x => x.CurrentPassword).WithMessage("New password must differ from current password.");
    }
}
