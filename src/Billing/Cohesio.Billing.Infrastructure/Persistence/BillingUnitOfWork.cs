using Cohesio.Billing.Application.Abstractions;
using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;

namespace Cohesio.Billing.Infrastructure.Persistence;

/// <summary>Transactional Unit of Work for <see cref="BillingDbContext"/>.</summary>
public sealed class BillingUnitOfWork(BillingDbContext dbContext, IDomainEventDispatcher dispatcher)
    : UnitOfWork<BillingDbContext>(dbContext, dispatcher), IBillingUnitOfWork;
