using FluentValidation;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Validates primary credential inputs for <see cref="SignInPlatformOperatorCommand"/> before reaching Identity verification.
/// </summary>
public sealed class SignInPlatformOperatorCommandValidator : AbstractValidator<SignInPlatformOperatorCommand>
{
    /// <summary>Initializes validation rules for Platform Operator sign-in.</summary>
    public SignInPlatformOperatorCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(256);
    }
}
