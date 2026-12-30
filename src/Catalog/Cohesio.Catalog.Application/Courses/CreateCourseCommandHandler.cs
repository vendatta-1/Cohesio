using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Application.Errors;
using Cohesio.Catalog.Domain;

namespace Cohesio.Catalog.Application.Courses;

/// <summary>Handles <see cref="CreateCourseCommand"/> by creating the Course and its initial v1 Draft version.</summary>
public sealed class CreateCourseCommandHandler(
    ICatalogRepository catalogRepository,
    ICatalogUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<CreateCourseCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreateCourseCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure<Guid>(CatalogErrors.ActorRequired());

        var slug = request.Slug.Trim().ToLowerInvariant();
        if (await catalogRepository.CourseSlugExistsAsync(request.AcademyId, slug, cancellationToken))
            return Result.Failure<Guid>(CatalogErrors.CourseSlugConflict(slug));

        var now = clock.UtcNow;
        var actor = currentActor.Actor;

        var course = Course.Create(
            Guid.NewGuid(),
            request.AcademyId,
            request.Title,
            slug,
            request.Summary,
            request.Description,
            request.ThumbnailUrl,
            request.CategoryId,
            request.DifficultyLevel,
            request.LanguageCode ?? "en",
            request.Visibility,
            now,
            actor);

        var initialVersion = CourseVersion.CreateDraft(Guid.NewGuid(), request.AcademyId, course.Id, 1, "Initial draft", now, actor);

        await catalogRepository.AddCourseAsync(course, cancellationToken);
        await catalogRepository.AddVersionAsync(initialVersion, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);

        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(course.Id);
    }
}
