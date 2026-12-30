using FluentValidation;

namespace Cohesio.People.Application.Associations;

/// <summary>Validates <see cref="LinkPersonToAccountCommand"/>.</summary>
public sealed class LinkPersonToAccountCommandValidator : AbstractValidator<LinkPersonToAccountCommand>
{
    public LinkPersonToAccountCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.PersonId).NotEmpty();
        RuleFor(x => x.AcademyAccountId).NotEmpty();
    }
}
