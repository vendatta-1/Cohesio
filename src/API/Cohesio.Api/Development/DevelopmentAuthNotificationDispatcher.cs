using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Authentication;
using Microsoft.Extensions.Logging;

namespace Cohesio.Api.Development;

/// <summary>
/// Development-only <see cref="IAuthNotificationDispatcher"/> that prints out-of-band verification
/// and password-reset tokens to Serilog Console and Seq so local developers can complete email verification
/// and password-reset workflows without an external SMTP provider.
/// Never registered in Staging or Production environments.
/// </summary>
public sealed class DevelopmentAuthNotificationDispatcher(
    ILogger<DevelopmentAuthNotificationDispatcher> logger) : IAuthNotificationDispatcher
{
    /// <inheritdoc />
    public Task DispatchAsync(AuthNotificationMessage message, CancellationToken cancellationToken = default)
    {
        logger.LogWarning(
            "[DEV-ONLY AUTH NOTIFICATION] Context={IdentityContext} Type={NotificationType} Recipient={RecipientEmail} ContextId={ContextId} ExpiresAtUtc={ExpiresAtUtc} Token={Token}",
            message.IdentityContext,
            message.Type,
            message.RecipientEmail,
            message.ContextId,
            message.ExpiresAtUtc,
            message.Token ?? "<none>");

        return Task.CompletedTask;
    }
}
