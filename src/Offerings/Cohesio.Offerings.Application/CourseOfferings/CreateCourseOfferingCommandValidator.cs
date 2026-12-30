using FluentValidation;

namespace Cohesio.Offerings.Application.CourseOfferings;

/// <summary>Validates <see cref="CreateCourseOfferingCommand"/>.</summary>
public sealed class CreateCourseOfferingCommandValidator : AbstractValidator<CreateCourseOfferingCommand>
{
    public CreateCourseOfferingCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.CourseVersionId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PriceAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Currency).MaximumLength(10);
        RuleFor(x => x.CapacityLimit).GreaterThan(0).When(x => x.CapacityLimit.HasValue);
    }
}
