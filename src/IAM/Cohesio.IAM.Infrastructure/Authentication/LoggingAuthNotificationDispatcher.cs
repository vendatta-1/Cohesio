using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Authentication;
using Microsoft.Extensions.Logging;

namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Default fallback <see cref="IAuthNotificationDispatcher"/> that logs authentication notification metadata
/// without writing raw secret tokens to application logs. Hosts can replace this registration with an
/// email or notification module adapter.
/// </summary>
public sealed class LoggingAuthNotificationDispatcher(
    ILogger<LoggingAuthNotificationDispatcher> logger) : IAuthNotificationDispatcher
{
    /// <inheritdoc />
    public Task DispatchAsync(AuthNotificationMessage message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation(
            "Queued {NotificationType} authentication notification for {IdentityContext} context (ContextId: {ContextId}).",
            message.Type,
            message.IdentityContext,
            message.ContextId);

        return Task.CompletedTask;
    }
}
