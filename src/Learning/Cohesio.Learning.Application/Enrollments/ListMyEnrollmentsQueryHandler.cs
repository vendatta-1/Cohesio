using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.Learning.Application.Abstractions;
using Cohesio.Learning.Application.Dtos;
using Cohesio.Learning.Application.Errors;

namespace Cohesio.Learning.Application.Enrollments;

/// <summary>Handles <see cref="ListMyEnrollmentsQuery"/>.</summary>
public sealed class ListMyEnrollmentsQueryHandler(
    ILearningRepository learningRepository,
    ICurrentActor currentActor)
    : IQueryHandler<ListMyEnrollmentsQuery, IReadOnlyList<EnrollmentDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<EnrollmentDto>>> Handle(ListMyEnrollmentsQuery request, CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<IReadOnlyList<EnrollmentDto>>(LearningErrors.ActorRequired());

        if (actor.ContextId is { } actorAcademyId && actorAcademyId != request.AcademyId)
            return Result.Failure<IReadOnlyList<EnrollmentDto>>(LearningErrors.WrongAcademyContext());

        var items = await learningRepository.ListEnrollmentsByAccountAsync(request.AcademyId, actor.ActorId, cancellationToken);
        IReadOnlyList<EnrollmentDto> dtos = items.Select(EnrollmentDto.FromEntity).ToList();
        return Result.Success(dtos);
    }
}
