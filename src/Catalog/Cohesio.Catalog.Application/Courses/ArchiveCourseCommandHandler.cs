using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Catalog.Application.Abstractions;
using Cohesio.Catalog.Application.Errors;

namespace Cohesio.Catalog.Application.Courses;

/// <summary>Handles <see cref="ArchiveCourseCommand"/>.</summary>
public sealed class ArchiveCourseCommandHandler(
    ICatalogRepository catalogRepository,
    ICatalogUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<ArchiveCourseCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ArchiveCourseCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure(CatalogErrors.ActorRequired());

        var course = await catalogRepository.GetCourseByIdAsync(request.AcademyId, request.CourseId, cancellationToken);
        if (course is null)
            return Result.Failure(CatalogErrors.CourseNotFound(request.CourseId));

        course.Archive(clock.UtcNow, currentActor.Actor);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
