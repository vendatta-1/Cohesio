using Cohesio.BuildingBlocks.Application.Persistence;

namespace Cohesio.Tenancy.Application.Abstractions;

/// <summary>Module-scoped Unit of Work committing Tenancy aggregate changes transactionally.</summary>
public interface ITenancyUnitOfWork : IUnitOfWork;
