using FluentValidation;

namespace Cohesio.Offerings.Application.Availability;

/// <summary>Validates <see cref="RequestBranchAvailabilityCommand"/>.</summary>
public sealed class RequestBranchAvailabilityCommandValidator : AbstractValidator<RequestBranchAvailabilityCommand>
{
    public RequestBranchAvailabilityCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}
