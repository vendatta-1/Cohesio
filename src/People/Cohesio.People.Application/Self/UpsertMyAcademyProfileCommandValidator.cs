using FluentValidation;

namespace Cohesio.People.Application.Self;

/// <summary>Validates <see cref="UpsertMyAcademyProfileCommand"/>.</summary>
public sealed class UpsertMyAcademyProfileCommandValidator : AbstractValidator<UpsertMyAcademyProfileCommand>
{
    public UpsertMyAcademyProfileCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Phone).MaximumLength(40);
        RuleFor(x => x.AvatarUrl).MaximumLength(500);
        RuleFor(x => x.EducationLevel).MaximumLength(120);
        RuleFor(x => x.Bio).MaximumLength(2000);
    }
}
