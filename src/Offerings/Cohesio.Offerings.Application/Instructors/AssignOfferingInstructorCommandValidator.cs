using FluentValidation;

namespace Cohesio.Offerings.Application.Instructors;

/// <summary>Validates <see cref="AssignOfferingInstructorCommand"/>.</summary>
public sealed class AssignOfferingInstructorCommandValidator : AbstractValidator<AssignOfferingInstructorCommand>
{
    public AssignOfferingInstructorCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.OfferingId).NotEmpty();
        RuleFor(x => x.InstructorPersonId).NotEmpty();
        RuleFor(x => x.RoleLabel).MaximumLength(100);
    }
}
