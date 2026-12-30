using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.Catalog.Application.Abstractions;

namespace Cohesio.Catalog.Infrastructure.Persistence;

/// <summary>Transactional Unit of Work for <see cref="CatalogDbContext"/>.</summary>
public sealed class CatalogUnitOfWork(CatalogDbContext dbContext, IDomainEventDispatcher dispatcher)
    : UnitOfWork<CatalogDbContext>(dbContext, dispatcher), ICatalogUnitOfWork;
