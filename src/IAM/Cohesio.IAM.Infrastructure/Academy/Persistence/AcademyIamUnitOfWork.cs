using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.IAM.Application.Academy.Abstractions;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence;

/// <summary>Unit of Work coordinating persistence and transactional domain event dispatch for <see cref="AcademyIamDbContext"/>.</summary>
internal sealed class AcademyIamUnitOfWork(
    AcademyIamDbContext dbContext,
    IDomainEventDispatcher domainEventDispatcher)
    : UnitOfWork<AcademyIamDbContext>(dbContext, domainEventDispatcher), IAcademyIamUnitOfWork;
