using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Email;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;

namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Outbox processor for <see cref="AuthNotificationEmailOutboxPayload.MessageType"/> that renders
/// transactional HTML/plain-text emails and delivers them via <see cref="IEmailSender"/>.
/// </summary>
public sealed class AuthNotificationOutboxProcessor(
    AuthEmailTemplateRenderer renderer,
    IEmailSender emailSender) : IOutboxMessageProcessor
{
    /// <inheritdoc />
    public bool CanHandle(string messageType) =>
        string.Equals(messageType, AuthNotificationEmailOutboxPayload.MessageType, StringComparison.Ordinal);

    /// <inheritdoc />
    public async Task ProcessAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var payload = JsonSerializer.Deserialize<AuthNotificationEmailOutboxPayload>(message.Payload)
            ?? throw new InvalidOperationException($"Outbox message '{message.Id}' payload could not be deserialized.");

        var email = renderer.Render(payload);
        await emailSender.SendAsync(email, cancellationToken);
    }
}
