using MediatR;
using Cohesio.BuildingBlocks.Application.Results;
namespace Cohesio.BuildingBlocks.Application.Messaging;

/// <summary>
/// Represents a query that requests data and returns it in a result.
/// </summary>
/// <typeparam name="TResponse">The type of data returned by the query.</typeparam>
public interface IQuery<TResponse> : IRequest<Result<TResponse>>
{
    
}