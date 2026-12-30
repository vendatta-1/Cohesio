using FluentValidation;

namespace Cohesio.Tenancy.Application.Academies;

/// <summary>Validates <see cref="CreateAcademyCommand"/>.</summary>
public sealed class CreateAcademyCommandValidator : AbstractValidator<CreateAcademyCommand>
{
    public CreateAcademyCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DisplayName).MaximumLength(200);
        RuleFor(x => x.PrimaryHostname).MaximumLength(255);
    }
}
