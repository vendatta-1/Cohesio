using Cohesio.BuildingBlocks.Application.Persistence;

namespace Cohesio.IAM.Application.Academy.Abstractions;

/// <summary>
/// Unit of Work dedicated to the resolved Academy's isolated database persistence boundary.
/// </summary>
public interface IAcademyIamUnitOfWork : IUnitOfWork;
