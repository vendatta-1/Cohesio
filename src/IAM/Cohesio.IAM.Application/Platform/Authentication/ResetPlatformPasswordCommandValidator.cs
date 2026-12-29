using FluentValidation;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Validates <see cref="ResetPlatformPasswordCommand"/> fields before verifying the hashed reset token.
/// </summary>
public sealed class ResetPlatformPasswordCommandValidator : AbstractValidator<ResetPlatformPasswordCommand>
{
    /// <summary>Initializes validation rules for Platform password reset.</summary>
    public ResetPlatformPasswordCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(512);
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(12).MaximumLength(256);
    }
}
