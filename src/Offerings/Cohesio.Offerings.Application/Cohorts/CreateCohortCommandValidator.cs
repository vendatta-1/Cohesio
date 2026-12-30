using FluentValidation;

namespace Cohesio.Offerings.Application.Cohorts;

/// <summary>Validates <see cref="CreateCohortCommand"/>.</summary>
public sealed class CreateCohortCommandValidator : AbstractValidator<CreateCohortCommand>
{
    public CreateCohortCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.OfferingId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.EndsAtUtc).GreaterThan(x => x.StartsAtUtc).When(x => x.EndsAtUtc.HasValue);
        RuleFor(x => x.CapacityLimit).GreaterThan(0).When(x => x.CapacityLimit.HasValue);
        RuleFor(x => x.TimeZone).MaximumLength(100);
    }
}
