using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Outbox;

/// <summary>
/// Enqueues persistent <see cref="OutboxMessage"/> records into the owning module's current unit of work / DbContext
/// so message publication commits atomically with business state transitions.
/// </summary>
public interface IOutboxWriter
{
    /// <summary>Adds an outbox message to the current persistence context.</summary>
    Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken = default);
}
