using FluentValidation;

namespace Cohesio.Learning.Application.Progress;

/// <summary>Validates <see cref="UpdateLessonProgressCommand"/>.</summary>
public sealed class UpdateLessonProgressCommandValidator : AbstractValidator<UpdateLessonProgressCommand>
{
    public UpdateLessonProgressCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.EnrollmentId).NotEmpty();
        RuleFor(x => x.LessonId).NotEmpty();
        RuleFor(x => x.LastPositionSeconds).GreaterThanOrEqualTo(0).When(x => x.LastPositionSeconds.HasValue);
    }
}
