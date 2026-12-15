using Cohesio.BuildingBlocks.Application.Results;
using MediatR;

namespace Cohesio.BuildingBlocks.Application.Messaging;

/// <summary>
/// Handles a command that returns a result without a value.
/// </summary>
/// <typeparam name="TCommand">The type of command to handle.</typeparam>
public interface ICommandHandler<in TCommand>:IRequestHandler<TCommand,Result>
where TCommand:ICommand
{

}

/// <summary>
/// Handles a command that returns a result with a value.
/// </summary>
/// <typeparam name="TCommand">The type of command to handle.</typeparam>
/// <typeparam name="TValue">The type of value returned by the command.</typeparam>
public interface ICommandHandler<in TCommand, TValue> : IRequestHandler<TCommand, Result<TValue>>
    where TCommand : ICommand<TValue>
{

}