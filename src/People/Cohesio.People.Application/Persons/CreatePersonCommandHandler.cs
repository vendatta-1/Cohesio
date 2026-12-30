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

namespace Cohesio.People.Application.Persons;

/// <summary>Handles <see cref="CreatePersonCommand"/>.</summary>
public sealed class CreatePersonCommandHandler(
    IPeopleRepository peopleRepository,
    IPeopleUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<CreatePersonCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(CreatePersonCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure<Guid>(PeopleErrors.ActorRequired());

        var person = Person.Create(
            Guid.NewGuid(),
            request.AcademyId,
            request.FirstName,
            request.LastName,
            request.Email,
            request.Phone,
            request.AvatarUrl,
            clock.UtcNow,
            currentActor.Actor);

        await peopleRepository.AddPersonAsync(person, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(person.Id);
    }
}
