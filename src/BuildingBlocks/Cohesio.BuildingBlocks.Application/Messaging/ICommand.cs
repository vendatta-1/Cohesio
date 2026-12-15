using Cohesio.BuildingBlocks.Application.Results;
using MediatR;

namespace Cohesio.BuildingBlocks.Application.Messaging;

/// <summary>
/// Represents a command that requests an operation returning a result without a value.
/// </summary>
public interface ICommand : IRequest<Result>
{

}

/// <summary>
/// Represents a command that requests an operation returning a result with a value.
/// </summary>
/// <typeparam name="TResponse">The type of the value returned by the command.</typeparam>
public interface ICommand<TResponse> : IRequest<Result< TResponse>>
{

}