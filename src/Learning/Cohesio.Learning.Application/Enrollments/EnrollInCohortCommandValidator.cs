using FluentValidation;

namespace Cohesio.Learning.Application.Enrollments;

/// <summary>Validates <see cref="EnrollInCohortCommand"/>.</summary>
public sealed class EnrollInCohortCommandValidator : AbstractValidator<EnrollInCohortCommand>
{
    public EnrollInCohortCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.CohortId).NotEmpty();
    }
}
