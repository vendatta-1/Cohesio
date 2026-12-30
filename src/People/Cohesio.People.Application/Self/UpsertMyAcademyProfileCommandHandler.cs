using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.People.Application.Abstractions;
using Cohesio.People.Application.Dtos;
using Cohesio.People.Application.Errors;
using Cohesio.People.Domain;

namespace Cohesio.People.Application.Self;

/// <summary>Handles <see cref="UpsertMyAcademyProfileCommand"/>, linking a new Person to the caller's AcademyAccount on first call.</summary>
public sealed class UpsertMyAcademyProfileCommandHandler(
    IPeopleRepository peopleRepository,
    IPeopleUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<UpsertMyAcademyProfileCommand, PersonDto>
{
    /// <inheritdoc />
    public async Task<Result<PersonDto>> Handle(UpsertMyAcademyProfileCommand request, CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<PersonDto>(PeopleErrors.ActorRequired());

        if (actor.ContextId is { } actorAcademyId && actorAcademyId != request.AcademyId)
            return Result.Failure<PersonDto>(PeopleErrors.WrongAcademyContext());

        var now = clock.UtcNow;
        var association = await peopleRepository.GetActiveAssociationByAccountAsync(request.AcademyId, actor.ActorId, cancellationToken);
        Person person;

        if (association is null)
        {
            person = Person.Create(Guid.NewGuid(), request.AcademyId, request.FirstName, request.LastName, request.Email, request.Phone, request.AvatarUrl, now, actor);
            await peopleRepository.AddPersonAsync(person, cancellationToken);

            var link = PersonAccountAssociation.Create(Guid.NewGuid(), request.AcademyId, person.Id, actor.ActorId, now, actor);
            await peopleRepository.AddAssociationAsync(link, cancellationToken);
        }
        else
        {
            person = (await peopleRepository.GetPersonByIdAsync(request.AcademyId, association.PersonId, cancellationToken))!;
            person.UpdateDetails(request.FirstName, request.LastName, request.Email, request.Phone, request.AvatarUrl, now, actor);
        }

        if (!string.IsNullOrWhiteSpace(request.EducationLevel) || !string.IsNullOrWhiteSpace(request.Bio))
        {
            var student = await peopleRepository.GetStudentProfileAsync(person.Id, cancellationToken);
            if (student is null)
            {
                await peopleRepository.AddStudentProfileAsync(
                    StudentProfile.Create(Guid.NewGuid(), request.AcademyId, person.Id, request.EducationLevel, request.Bio, now, actor),
                    cancellationToken);
            }
            else
            {
                student.Update(request.EducationLevel, request.Bio, now, actor);
            }
        }

        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<PersonDto>(save.Error) : Result.Success(PersonDto.FromEntity(person));
    }
}
