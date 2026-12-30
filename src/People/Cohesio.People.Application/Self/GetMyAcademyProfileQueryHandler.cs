using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.People.Application.Abstractions;
using Cohesio.People.Application.Dtos;
using Cohesio.People.Application.Errors;

namespace Cohesio.People.Application.Self;

/// <summary>Handles <see cref="GetMyAcademyProfileQuery"/> by resolving the current actor's Academy account link.</summary>
public sealed class GetMyAcademyProfileQueryHandler(
    IPeopleRepository peopleRepository,
    ICurrentActor currentActor)
    : IQueryHandler<GetMyAcademyProfileQuery, MyAcademyProfileDto>
{
    /// <inheritdoc />
    public async Task<Result<MyAcademyProfileDto>> Handle(GetMyAcademyProfileQuery request, CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<MyAcademyProfileDto>(PeopleErrors.ActorRequired());

        if (actor.ContextId is { } actorAcademyId && actorAcademyId != request.AcademyId)
            return Result.Failure<MyAcademyProfileDto>(PeopleErrors.WrongAcademyContext());

        var association = await peopleRepository.GetActiveAssociationByAccountAsync(request.AcademyId, actor.ActorId, cancellationToken);
        if (association is null)
            return Result.Success(new MyAcademyProfileDto(false, null, null, null, null, null));

        var person = await peopleRepository.GetPersonByIdAsync(request.AcademyId, association.PersonId, cancellationToken);
        if (person is null)
            return Result.Success(new MyAcademyProfileDto(false, null, null, null, null, null));

        var student = await peopleRepository.GetStudentProfileAsync(person.Id, cancellationToken);
        var instructor = await peopleRepository.GetInstructorProfileAsync(person.Id, cancellationToken);

        return Result.Success(new MyAcademyProfileDto(
            true,
            PersonDto.FromEntity(person),
            student?.EducationLevel,
            student?.Bio,
            instructor?.Headline,
            instructor?.Biography));
    }
}
