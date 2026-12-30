using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.People.Application.Abstractions;

namespace Cohesio.People.Infrastructure.Persistence;

/// <summary>Transactional Unit of Work for <see cref="PeopleDbContext"/>.</summary>
public sealed class PeopleUnitOfWork(PeopleDbContext dbContext, IDomainEventDispatcher dispatcher)
    : UnitOfWork<PeopleDbContext>(dbContext, dispatcher), IPeopleUnitOfWork;
