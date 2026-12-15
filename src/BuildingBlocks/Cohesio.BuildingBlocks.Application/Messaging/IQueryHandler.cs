using Cohesio.BuildingBlocks.Application.Results;
using MediatR;

namespace Cohesio.BuildingBlocks.Application.Messaging;

/// <summary>
/// Handles a query and returns the requested data in a result.
/// </summary>
/// <typeparam name="TQuery">The type of query to handle.</typeparam>
/// <typeparam name="TResponse">The type of data returned by the query.</typeparam>
public interface IQueryHandler<in TQuery, TResponse> : IRequestHandler<TQuery,Result<TResponse>>
    where TQuery:IQuery<TResponse>
{
    
}