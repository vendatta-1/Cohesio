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

namespace Cohesio.Catalog.Application.Versions;

/// <summary>Handles <see cref="CreateCourseDraftVersionCommand"/>.</summary>
public sealed class CreateCourseDraftVersionCommandHandler(
    ICatalogRepository catalogRepository,
    ICatalogUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<CreateCourseDraftVersionCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreateCourseDraftVersionCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure<Guid>(CatalogErrors.ActorRequired());

        var course = await catalogRepository.GetCourseByIdAsync(request.AcademyId, request.CourseId, cancellationToken);
        if (course is null)
            return Result.Failure<Guid>(CatalogErrors.CourseNotFound(request.CourseId));

        var nextNumber = (await catalogRepository.GetMaxVersionNumberAsync(course.Id, cancellationToken)) + 1;
        var version = CourseVersion.CreateDraft(
            Guid.NewGuid(),
            request.AcademyId,
            course.Id,
            nextNumber,
            request.ChangeSummary,
            clock.UtcNow,
            currentActor.Actor);

        await catalogRepository.AddVersionAsync(version, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(version.Id);
    }
}
