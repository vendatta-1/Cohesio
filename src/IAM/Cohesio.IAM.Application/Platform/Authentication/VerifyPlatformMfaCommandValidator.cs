using FluentValidation;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Validates challenge and verification code parameters for <see cref="VerifyPlatformMfaCommand"/>.
/// </summary>
public sealed class VerifyPlatformMfaCommandValidator : AbstractValidator<VerifyPlatformMfaCommand>
{
    /// <summary>Initializes validation rules for Platform MFA verification.</summary>
    public VerifyPlatformMfaCommandValidator()
    {
        RuleFor(x => x.ChallengeId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(64);
    }
}
