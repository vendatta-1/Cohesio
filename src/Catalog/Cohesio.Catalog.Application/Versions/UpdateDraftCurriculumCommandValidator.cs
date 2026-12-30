using FluentValidation;

namespace Cohesio.Catalog.Application.Versions;

/// <summary>Validates <see cref="UpdateDraftCurriculumCommand"/>.</summary>
public sealed class UpdateDraftCurriculumCommandValidator : AbstractValidator<UpdateDraftCurriculumCommand>
{
    public UpdateDraftCurriculumCommandValidator()
    {
        RuleFor(x => x.AcademyId).NotEmpty();
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.VersionId).NotEmpty();
        RuleFor(x => x.Sections).NotNull();
        RuleForEach(x => x.Sections).ChildRules(section =>
        {
            section.RuleFor(s => s.Title).NotEmpty().MaximumLength(200);
            section.RuleFor(s => s.Lessons).NotNull();
            section.RuleForEach(s => s.Lessons).ChildRules(lesson =>
            {
                lesson.RuleFor(l => l.Title).NotEmpty().MaximumLength(200);
            });
        });
    }
}
