using FluentValidation;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Validates <see cref="ForgotPlatformPasswordCommand"/> email syntax.
/// </summary>
public sealed class ForgotPlatformPasswordCommandValidator : AbstractValidator<ForgotPlatformPasswordCommand>
{
    /// <summary>Initializes validation rules for Platform password recovery initiation.</summary>
    public ForgotPlatformPasswordCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
    }
}
