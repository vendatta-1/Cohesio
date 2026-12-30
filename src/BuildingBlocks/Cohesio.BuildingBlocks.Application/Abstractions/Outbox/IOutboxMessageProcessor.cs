using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Outbox;

/// <summary>
/// Transport or handler processor invoked by the background Outbox dispatcher for matching <see cref="OutboxMessage.MessageType"/> values.
/// </summary>
public interface IOutboxMessageProcessor
{
    /// <summary>Returns <c>true</c> if this processor handles the given <paramref name="messageType"/>.</summary>
    bool CanHandle(string messageType);

    /// <summary>Processes or publishes the claimed outbox message outside any open database transaction.</summary>
    Task ProcessAsync(OutboxMessage message, CancellationToken cancellationToken = default);
}
