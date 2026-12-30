using FluentValidation;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>Validates <see cref="ProvisionPlatformOperatorCommand"/> inputs.</summary>
public sealed class ProvisionPlatformOperatorCommandValidator : AbstractValidator<ProvisionPlatformOperatorCommand>
{
    /// <summary>Initializes validation rules for Platform Operator provisioning.</summary>
    public ProvisionPlatformOperatorCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InitialPassword).NotEmpty().MinimumLength(12).MaximumLength(256);
    }
}
