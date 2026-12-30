using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.People.Application.Abstractions;
using Cohesio.People.Application.Errors;
using Cohesio.People.Domain;

namespace Cohesio.People.Application.Profiles;

/// <summary>Handles <see cref="UpsertInstructorProfileCommand"/>.</summary>
public sealed class UpsertInstructorProfileCommandHandler(
    IPeopleRepository peopleRepository,
    IPeopleUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<UpsertInstructorProfileCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(UpsertInstructorProfileCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure<Guid>(PeopleErrors.ActorRequired());

        var person = await peopleRepository.GetPersonByIdAsync(request.AcademyId, request.PersonId, cancellationToken);
        if (person is null)
            return Result.Failure<Guid>(PeopleErrors.PersonNotFound(request.PersonId));

        var now = clock.UtcNow;
        var actor = currentActor.Actor;

        var existing = await peopleRepository.GetInstructorProfileAsync(person.Id, cancellationToken);
        if (existing is null)
        {
            var created = InstructorProfile.Create(Guid.NewGuid(), request.AcademyId, person.Id, request.Headline, request.Biography, request.Qualifications, request.AreasOfExpertise, now, actor);
            await peopleRepository.AddInstructorProfileAsync(created, cancellationToken);
            var createdSave = await unitOfWork.SaveChangesAsync(cancellationToken);
            return createdSave.IsFailure ? Result.Failure<Guid>(createdSave.Error) : Result.Success(created.Id);
        }

        existing.Update(request.Headline, request.Biography, request.Qualifications, request.AreasOfExpertise, now, actor);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(existing.Id);
    }
}
