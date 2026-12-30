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

namespace Cohesio.People.Application.Associations;

/// <summary>Handles <see cref="LinkPersonToAccountCommand"/> enforcing 1:1 uniqueness per Academy.</summary>
public sealed class LinkPersonToAccountCommandHandler(
    IPeopleRepository peopleRepository,
    IPeopleUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock)
    : ICommandHandler<LinkPersonToAccountCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(LinkPersonToAccountCommand request, CancellationToken cancellationToken)
    {
        if (currentActor.Actor is null)
            return Result.Failure<Guid>(PeopleErrors.ActorRequired());

        var person = await peopleRepository.GetPersonByIdAsync(request.AcademyId, request.PersonId, cancellationToken);
        if (person is null)
            return Result.Failure<Guid>(PeopleErrors.PersonNotFound(request.PersonId));

        if (await peopleRepository.AssociationConflictExistsAsync(request.AcademyId, request.PersonId, request.AcademyAccountId, cancellationToken))
            return Result.Failure<Guid>(PeopleErrors.AssociationConflict());

        var association = PersonAccountAssociation.Create(
            Guid.NewGuid(),
            request.AcademyId,
            request.PersonId,
            request.AcademyAccountId,
            clock.UtcNow,
            currentActor.Actor);

        await peopleRepository.AddAssociationAsync(association, cancellationToken);
        var save = await unitOfWork.SaveChangesAsync(cancellationToken);
        return save.IsFailure ? Result.Failure<Guid>(save.Error) : Result.Success(association.Id);
    }
}
