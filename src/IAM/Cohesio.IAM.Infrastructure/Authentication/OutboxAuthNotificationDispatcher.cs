using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Infrastructure.Academy.Persistence;
using Cohesio.IAM.Infrastructure.Platform.Persistence;
using Cohesio.IAM.Infrastructure.Tenant.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cohesio.IAM.Infrastructure.Authentication;

/// <summary>
/// Outbox-backed <see cref="IAuthNotificationDispatcher"/> that persists every authentication notification
/// (<c>EmailVerification</c>, <c>PasswordReset</c>, <c>SecurityAlert</c>) into the originating IAM context's
/// <c>outbox_messages</c> table so background workers deliver emails reliably with retries and dead-lettering.
/// </summary>
public sealed class OutboxAuthNotificationDispatcher(
    IServiceProvider serviceProvider,
    IClock clock,
    IOptions<AuthEmailOptions> options,
    ILogger<OutboxAuthNotificationDispatcher> logger) : IAuthNotificationDispatcher
{
    /// <inheritdoc />
    public async Task DispatchAsync(AuthNotificationMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var now = clock.UtcNow;
        var payload = new AuthNotificationEmailOutboxPayload(
            message.IdentityContext,
            message.Type,
            message.RecipientEmail,
            message.Token,
            message.ExpiresAtUtc,
            message.ContextId);

        var outboxMessage = OutboxMessage.Create(
            AuthNotificationEmailOutboxPayload.MessageType,
            AuthNotificationEmailOutboxPayload.SchemaVersion,
            JsonSerializer.Serialize(payload),
            occurredAtUtc: now,
            createdAtUtc: now);

        DbContext? targetContext = message.IdentityContext switch
        {
            IdentityContext.Platform => serviceProvider.GetService<PlatformIamDbContext>(),
            IdentityContext.Tenant => serviceProvider.GetService<TenantIamDbContext>(),
            IdentityContext.Academy => serviceProvider.GetService<AcademyIamDbContext>(),
            _ => null
        };

        if (targetContext is not null)
        {
            targetContext.Set<OutboxMessage>().Add(outboxMessage);
            await targetContext.SaveChangesAsync(cancellationToken);
        }

        if (options.Value.LogTokensInDevelopment)
        {
            logger.LogWarning(
                "[DEV-ONLY AUTH NOTIFICATION] OutboxId={OutboxId} Context={IdentityContext} Type={NotificationType} Recipient={RecipientEmail} ContextId={ContextId} ExpiresAtUtc={ExpiresAtUtc} Token={Token}",
                outboxMessage.Id,
                message.IdentityContext,
                message.Type,
                message.RecipientEmail,
                message.ContextId,
                message.ExpiresAtUtc,
                message.Token ?? "<none>");
        }
        else
        {
            logger.LogInformation(
                "Enqueued Outbox auth notification {OutboxId} ({NotificationType}) for {IdentityContext} context.",
                outboxMessage.Id,
                message.Type,
                message.IdentityContext);
        }
    }
}
