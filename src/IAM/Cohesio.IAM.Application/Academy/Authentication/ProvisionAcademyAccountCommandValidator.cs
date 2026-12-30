using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>Validates <see cref="ProvisionAcademyAccountCommand"/> inputs.</summary>
public sealed class ProvisionAcademyAccountCommandValidator : AbstractValidator<ProvisionAcademyAccountCommand>
{
    /// <summary>Initializes validation rules for Academy Account provisioning.</summary>
    public ProvisionAcademyAccountCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InitialPassword).NotEmpty().MinimumLength(8).MaximumLength(256);
    }
}
