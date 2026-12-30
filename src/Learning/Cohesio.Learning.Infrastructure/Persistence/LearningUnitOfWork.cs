using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Infrastructure.Persistence;
using Cohesio.Learning.Application.Abstractions;

namespace Cohesio.Learning.Infrastructure.Persistence;

/// <summary>Transactional Unit of Work for <see cref="LearningDbContext"/>.</summary>
public sealed class LearningUnitOfWork(LearningDbContext dbContext, IDomainEventDispatcher dispatcher)
    : UnitOfWork<LearningDbContext>(dbContext, dispatcher), ILearningUnitOfWork;
