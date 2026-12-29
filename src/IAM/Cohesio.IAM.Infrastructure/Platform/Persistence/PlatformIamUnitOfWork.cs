using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Application.Platform.Abstractions;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence;

internal sealed class PlatformIamUnitOfWork(
    PlatformIamDbContext dbContext,
    IDomainEventDispatcher domainEventDispatcher)
    : UnitOfWork<PlatformIamDbContext>(dbContext, domainEventDispatcher), IPlatformIamUnitOfWork;
