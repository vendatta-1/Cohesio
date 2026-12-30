using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.Offerings.Application.Abstractions;

namespace Cohesio.Offerings.Infrastructure.Persistence;

/// <summary>Transactional Unit of Work for <see cref="OfferingsDbContext"/>.</summary>
public sealed class OfferingsUnitOfWork(OfferingsDbContext dbContext, IDomainEventDispatcher dispatcher)
    : UnitOfWork<OfferingsDbContext>(dbContext, dispatcher), IOfferingsUnitOfWork;
