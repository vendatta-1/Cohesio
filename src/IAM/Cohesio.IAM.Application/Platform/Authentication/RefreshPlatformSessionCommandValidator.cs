using FluentValidation;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Validates <see cref="RefreshPlatformSessionCommand"/> inputs before token rotation.
/// </summary>
public sealed class RefreshPlatformSessionCommandValidator : AbstractValidator<RefreshPlatformSessionCommand>
{
    /// <summary>Initializes validation rules for Platform session refresh.</summary>
    public RefreshPlatformSessionCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty().MaximumLength(512);
    }
}
