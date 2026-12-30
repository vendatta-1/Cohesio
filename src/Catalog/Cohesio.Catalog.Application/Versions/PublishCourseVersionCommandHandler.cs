using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Application.Errors;
using Cohesio.Catalog.Domain;

namespace Cohesio.Catalog.Application.Versions;

/// <summary>Handles <see cref="PublishCourseVersionCommand"/>.</summary>
public sealed class PublishCourseVersionCommandHandler(
    ICatalogRepository catalogRepository,
    ICatalogUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<PublishCourseVersionCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(PublishCourseVersionCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure(CatalogErrors.ActorRequired());

        var course = await catalogRepository.GetCourseByIdAsync(request.AcademyId, request.CourseId, cancellationToken);
        if (course is null)
            return Result.Failure(CatalogErrors.CourseNotFound(request.CourseId));

        var version = await catalogRepository.GetVersionByIdAsync(request.AcademyId, course.Id, request.VersionId, cancellationToken);
        if (version is null)
            return Result.Failure(CatalogErrors.VersionNotFound(request.VersionId));

        if (version.Status != CourseVersionStatus.Draft)
            return Result.Failure(CatalogErrors.VersionImmutable());

        var sections = await catalogRepository.ListSectionsAsync(version.Id, cancellationToken);
        var lessons = await catalogRepository.ListLessonsAsync(version.Id, cancellationToken);
        if (sections.Count == 0 || lessons.Count == 0)
            return Result.Failure(CatalogErrors.VersionEmptyForPublish());

        var now = clock.UtcNow;
        var actor = currentActor.Actor;

        version.Publish(sections.Count, lessons.Count, now, actor);
        course.MarkPublished(version.Id, now, actor);

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
