using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.Tenancy.Application.Abstractions;

namespace Cohesio.Tenancy.Infrastructure.Persistence;

/// <summary>Transactional Unit of Work for <see cref="TenancyDbContext"/>.</summary>
public sealed class TenancyUnitOfWork(TenancyDbContext dbContext, IDomainEventDispatcher dispatcher)
    : UnitOfWork<TenancyDbContext>(dbContext, dispatcher), ITenancyUnitOfWork;
