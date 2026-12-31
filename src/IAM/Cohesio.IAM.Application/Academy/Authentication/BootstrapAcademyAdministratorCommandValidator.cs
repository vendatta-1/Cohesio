using FluentValidation;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>Validates <see cref="BootstrapAcademyAdministratorCommand"/> inputs.</summary>
public sealed class BootstrapAcademyAdministratorCommandValidator
    : AbstractValidator<BootstrapAcademyAdministratorCommand>
{
    /// <summary>Initializes validation rules for bootstrapping an Academy administrator.</summary>
    public BootstrapAcademyAdministratorCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.InitialPassword).NotEmpty().MinimumLength(8).MaximumLength(128);
    }
}
