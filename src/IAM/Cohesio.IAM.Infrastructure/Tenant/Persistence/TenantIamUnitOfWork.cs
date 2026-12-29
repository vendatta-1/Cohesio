using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Application.Tenant.Abstractions;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence;

internal sealed class TenantIamUnitOfWork(
    TenantIamDbContext dbContext,
    IDomainEventDispatcher domainEventDispatcher)
    : UnitOfWork<TenantIamDbContext>(dbContext, domainEventDispatcher), ITenantIamUnitOfWork;
