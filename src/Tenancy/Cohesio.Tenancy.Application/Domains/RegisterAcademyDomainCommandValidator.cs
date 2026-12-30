using FluentValidation;

namespace Cohesio.Tenancy.Application.Domains;

/// <summary>Validates <see cref="RegisterAcademyDomainCommand"/>.</summary>
public sealed class RegisterAcademyDomainCommandValidator : AbstractValidator<RegisterAcademyDomainCommand>
{
    public RegisterAcademyDomainCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.Hostname).NotEmpty().MaximumLength(255);
        RuleFor(x => x.DomainType).IsInEnum();
    }
}
