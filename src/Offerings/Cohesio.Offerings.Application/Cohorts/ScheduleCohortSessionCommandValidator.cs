using FluentValidation;

namespace Cohesio.Offerings.Application.Cohorts;

/// <summary>Validates <see cref="ScheduleCohortSessionCommand"/>.</summary>
public sealed class ScheduleCohortSessionCommandValidator : AbstractValidator<ScheduleCohortSessionCommand>
{
    public ScheduleCohortSessionCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.CohortId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.EndsAtUtc).GreaterThan(x => x.StartsAtUtc);
        RuleFor(x => x.MeetingUrl).MaximumLength(1000);
        RuleFor(x => x.LocationLabel).MaximumLength(200);
    }
}
