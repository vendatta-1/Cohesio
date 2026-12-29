using FluentValidation;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Validates <see cref="ConfirmPlatformMfaEnrollmentCommand"/>.
/// </summary>
public sealed class ConfirmPlatformMfaEnrollmentCommandValidator : AbstractValidator<ConfirmPlatformMfaEnrollmentCommand>
{
    /// <summary>Initializes validation rules for Platform MFA enrollment confirmation.</summary>
    public ConfirmPlatformMfaEnrollmentCommandValidator()
    {
        RuleFor(x => x.VerificationCode).NotEmpty().MaximumLength(32);
    }
}
