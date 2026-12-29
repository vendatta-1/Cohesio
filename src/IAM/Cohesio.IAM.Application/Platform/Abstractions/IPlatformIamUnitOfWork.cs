using Cohesio.BuildingBlocks.Application.Persistence;

namespace Cohesio.IAM.Application.Platform.Abstractions;

/// <summary>
/// Unit of Work dedicated to Platform IAM persistence in the Control Plane database.
/// </summary>
public interface IPlatformIamUnitOfWork : IUnitOfWork;
